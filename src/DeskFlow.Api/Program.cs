using System.Text.Json;
using DeskFlow.Api.Erros;
using DeskFlow.Api.Json;
using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Common;
using DeskFlow.Application.Painel;
using DeskFlow.Application.Tickets;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Persistence;
using DeskFlow.Infrastructure.Seguranca;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;

const string ValorInvalido = "O valor informado não é válido.";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers(options =>
    {
        // A lista de erros usa o nome do campo no JSON, "titulo", e não o da propriedade em C#, "Titulo".
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());

        // Sem isto, o JSON que não pode ser lido acusaria também a falta de "request", um nome que só existe no código.
        // Em troca, campo obrigatório de DTO precisa sempre do [Required], que também dá a mensagem em português.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        options.ModelBindingMessageProvider.SetMissingRequestBodyRequiredValueAccessor(
            () => "Os dados da requisição são obrigatórios.");

        // Parâmetro da URL que não é número, como "?pagina=abc", ou que vem sem valor, como "?pagina=". O texto do .NET
        // está em inglês.
        options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => ValorInvalido);
        options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => ValorInvalido);
    })
    .AddJsonOptions(options => AdicionarEnumsPeloNome(options.JsonSerializerOptions))
    .ConfigureApiBehaviorOptions(options =>
    {
        var criarRespostaPadrao = options.InvalidModelStateResponseFactory;

        options.InvalidModelStateResponseFactory = contexto =>
        {
            TrocarMensagensDeLeitura(contexto.ModelState);

            return criarRespostaPadrao(contexto);
        };
    });

// O OpenAPI não lê as opções dos controllers, e sim estas. Sem os conversores aqui também, a documentação
// mostraria os enums como número, que a API recusa.
builder.Services.ConfigureHttpJsonOptions(options =>
    AdicionarEnumsPeloNome(options.SerializerOptions));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// Devolve o contexto já registrado acima. Com AddScoped<IAppDbContext, AppDbContext>(), a mesma requisição poderia ter dois
// contextos, e o que um alterasse não seria gravado pelo outro.
builder.Services.AddScoped<IAppDbContext>(servicos => servicos.GetRequiredService<AppDbContext>());

// Sem o ValidateOnStart, a configuração só seria conferida no primeiro uso, e a API iniciaria sem a chave (RNF-15).
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Um só de cada para a API inteira porque não guardam nada da requisição.
builder.Services.AddSingleton<IHashDeSenha, HashDeSenha>();
builder.Services.AddSingleton<IGeradorDeToken, GeradorDeToken>();

builder.Services.AddScoped<IUsuarioAtual, UsuarioFixo>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddScoped<IPainelConsulta, PainelConsulta>();

var app = builder.Build();

// O RunAsync já confere o que o ValidateOnStart registrou, mas só depois da carga de desenvolvimento. Aqui, quem esqueceu a
// chave vê esse erro antes de a API mexer no banco.
app.Services.GetRequiredService<IStartupValidator>().Validate();

// O AddProblemDetails e o AddExceptionHandler só registram o que usar. Quem age, na exceção e na rota inexistente,
// são estes dois.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    // O contexto é criado por requisição, e aqui ainda não há nenhuma: o escopo faz o papel dela.
    await using var escopo = app.Services.CreateAsyncScope();
    var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    var hashDeSenha = escopo.ServiceProvider.GetRequiredService<IHashDeSenha>();
    var relogio = escopo.ServiceProvider.GetRequiredService<TimeProvider>();

    await CargaDeDesenvolvimento.PrepararAsync(contexto, new UsuarioFixo().Id, hashDeSenha, relogio);
}

await app.RunAsync();

static void AdicionarEnumsPeloNome(JsonSerializerOptions opcoes)
{
    opcoes.Converters.Add(new EnumPeloNomeConverter<Prioridade>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<Modulo>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<StatusTicket>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<Perfil>());
}

// O texto do .NET para o JSON que não pode ser lido está em inglês e mostra o nome da classe que receberia os dados.
static void TrocarMensagensDeLeitura(ModelStateDictionary erros)
{
    foreach (var (campo, entrada) in erros)
    {
        // Só o erro de leitura tem o "$", que é a raiz do JSON. O de validação traz o nome do campo.
        if (campo.StartsWith('$'))
        {
            entrada.Errors.Clear();
            entrada.Errors.Add(ValorInvalido);
        }
    }
}
