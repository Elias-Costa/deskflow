using System.Text.Json;
using DeskFlow.Api.Erros;
using DeskFlow.Api.Json;
using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Tickets;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    AdicionarEnumsPeloNome(options.JsonSerializerOptions));

// O OpenAPI não lê as opções dos controllers, e sim estas. Sem os conversores aqui também, a documentação
// mostraria os enums como número, que a API recusa.
builder.Services.ConfigureHttpJsonOptions(options =>
    AdicionarEnumsPeloNome(options.SerializerOptions));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

builder.Services.AddSingleton(TimeProvider.System);

// Singleton porque os chamados precisam sobreviver à requisição que os criou.
builder.Services.AddSingleton<TicketsEmMemoria>();
builder.Services.AddScoped<IUsuarioAtual, UsuarioFixo>();
builder.Services.AddScoped<TicketService>();

var app = builder.Build();

// O AddProblemDetails e o AddExceptionHandler só registram o que usar. Quem age, na exceção e na rota inexistente,
// são estes dois.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.Run();

static void AdicionarEnumsPeloNome(JsonSerializerOptions opcoes)
{
    opcoes.Converters.Add(new EnumPeloNomeConverter<Prioridade>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<Modulo>());
    opcoes.Converters.Add(new EnumPeloNomeConverter<StatusTicket>());
}
