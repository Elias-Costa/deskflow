using System.Text;
using System.Text.Json;
using DeskFlow.Api.Documentacao;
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
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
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

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = contexto =>
    {
        // O 401 de quem não enviou um token válido nasce na autenticação, sem mensagem. O do login incorreto já traz a sua.
        if (contexto.ProblemDetails.Status == StatusCodes.Status401Unauthorized)
        {
            contexto.ProblemDetails.Detail ??= "É preciso entrar no sistema para continuar.";
        }

        // O 403 da policy também nasce sem mensagem. O do caso de uso já traz esta mesma.
        if (contexto.ProblemDetails.Status == StatusCodes.Status403Forbidden)
        {
            contexto.ProblemDetails.Detail ??= AcessoNegadoException.Mensagem;
        }
    });
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<TokenNaDocumentacao>();
    options.AddOperationTransformer<TokenNaDocumentacao>();
});

builder.Services.AddSingleton(TimeProvider.System);

// Um só de cada para a API inteira porque não guardam nada da requisição.
builder.Services.AddSingleton<ITratadorDeTicketResolvido, ConviteParaPesquisaNoLog>();
builder.Services.AddSingleton<PublicarEventosInterceptor>();

// O interceptor vem dos serviços, e não de um new, porque o tratador precisa do log e os testes trocam o tratador por outro.
builder.Services.AddDbContext<AppDbContext>((servicos, options) => options
    .UseSqlServer(builder.Configuration.GetConnectionString("Default"))
    .AddInterceptors(servicos.GetRequiredService<PublicarEventosInterceptor>()));

// Devolve o contexto já registrado acima. Com AddScoped<IAppDbContext, AppDbContext>(), a mesma requisição poderia ter dois
// contextos, e o que um alterasse não seria gravado pelo outro.
builder.Services.AddScoped<IAppDbContext>(servicos => servicos.GetRequiredService<AppDbContext>());

// Sem o ValidateOnStart, a configuração só seria conferida no primeiro uso, e a API iniciaria sem a chave (RNF-15).
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection("Jwt"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

// Fora do AddJwtBearer porque a chave e o relógio são serviços, e ele não os recebe.
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>, TimeProvider>(ConfigurarValidacaoDoToken);

// Os perfis saem do domínio, e não de uma lista escrita aqui, para que exista uma definição só de atendente e
// uma só de admin.
var perfisDeAtendente = Enum.GetValues<Perfil>()
    .Where(perfil => perfil.EhAtendente())
    .Select(perfil => perfil.ToString());

var perfisDeAdmin = Enum.GetValues<Perfil>()
    .Where(perfil => perfil.EhAdmin())
    .Select(perfil => perfil.ToString());

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Politicas.Atendente, policy => policy.RequireClaim(UsuarioDoToken.CampoDoPerfil, perfisDeAtendente))
    .AddPolicy(Politicas.Admin, policy => policy.RequireClaim(UsuarioDoToken.CampoDoPerfil, perfisDeAdmin));

// Sem nenhuma origem na configuração, a lista fica vazia e nenhuma é liberada (RNF-16).
var origensPermitidas = builder.Configuration.GetSection("Cors:Origens").Get<string[]>() ?? [];

// Só a origem é restrita. Uma lista de métodos e de cabeçalhos repetiria a dos controllers, e quem decide o que cada pessoa
// pode fazer é o token.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(origensPermitidas)
    .AllowAnyMethod()
    .AllowAnyHeader()));

// Um só de cada para a API inteira porque não guardam nada da requisição.
builder.Services.AddSingleton<IHashDeSenha, HashDeSenha>();
builder.Services.AddSingleton<IGeradorDeToken, GeradorDeToken>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioAtual, UsuarioDoToken>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TicketService>();
builder.Services.AddScoped<IPainelConsulta, PainelConsulta>();
builder.Services.AddScoped<PainelService>();
builder.Services.AddScoped<UsuarioService>();

// Sem nenhuma conferência registrada: o /health diz só se a API está no ar, e não se o banco responde (RNF-19).
builder.Services.AddHealthChecks();

var app = builder.Build();

// O RunAsync já confere o que o ValidateOnStart registrou, mas só depois da carga de desenvolvimento. Aqui, quem esqueceu a
// chave vê esse erro antes de a API mexer no banco.
app.Services.GetRequiredService<IStartupValidator>().Validate();

// O AddProblemDetails e o AddExceptionHandler só registram o que usar. Quem age, na exceção e na rota inexistente,
// são estes dois.
app.UseExceptionHandler();
app.UseStatusCodePages();

// Antes da autenticação, para que o 401 também leve o cabeçalho de liberação. Sem ele, o navegador esconde a resposta, e a
// tela não saberia que precisa voltar ao login (RF-02).
app.UseCors();

// Sem estas duas linhas, o ASP.NET Core faria a mesma coisa antes do UseStatusCodePages, e o 401 sairia sem corpo.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// O AllowAnonymous mantém a rota aberta mesmo que o login passe a ser exigido na API inteira.
app.MapHealthChecks("/health").AllowAnonymous();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    // O contexto é criado por requisição, e aqui ainda não há nenhuma: o escopo faz o papel dela.
    await using var escopo = app.Services.CreateAsyncScope();
    var contexto = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
    var hashDeSenha = escopo.ServiceProvider.GetRequiredService<IHashDeSenha>();
    var relogio = escopo.ServiceProvider.GetRequiredService<TimeProvider>();

    await CargaDeDesenvolvimento.PrepararAsync(contexto, hashDeSenha, relogio);
}

await app.RunAsync();

static void AdicionarEnumsPeloNome(JsonSerializerOptions opcoes)
{
    opcoes.Converters.Add(new EnumPeloNomeConverter<Prioridade>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<Modulo>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<StatusTicket>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<Perfil>());
}

static void ConfigurarValidacaoDoToken(
    JwtBearerOptions options, IOptions<JwtOptions> opcoesDoToken, TimeProvider relogio)
{
    var jwt = opcoesDoToken.Value;

    // Mantém os nomes que o token traz, como "sub". O padrão é trocá-los por outros, mais antigos.
    options.MapInboundClaims = false;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Emissor,
        ValidAudience = jwt.Audiencia,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Chave)),

        // A conferência da biblioteca usa o relógio da máquina (RNF-03) e tolera 5 minutos além das 2 horas (RNF-14). Esta a
        // substitui por inteiro, e por isso olha também o início. Faltando uma das datas, a comparação é falsa e o token
        // é recusado.
        LifetimeValidator = (inicio, fim, _, _) =>
        {
            var agora = relogio.GetUtcNow().UtcDateTime;

            return inicio <= agora && agora < fim;
        },
    };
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
