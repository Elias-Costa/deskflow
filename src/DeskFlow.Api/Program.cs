using DeskFlow.Api.Json;
using DeskFlow.Api.Usuarios;
using DeskFlow.Application.Tickets;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new EnumPeloNomeConverter<Prioridade>());
    options.JsonSerializerOptions.Converters.Add(new EnumPeloNomeConverter<Modulo>());
    options.JsonSerializerOptions.Converters.Add(new EnumPeloNomeConverter<StatusTicket>());
});
builder.Services.AddProblemDetails();

builder.Services.AddSingleton(TimeProvider.System);

// Singleton porque os chamados precisam sobreviver à requisição que os criou.
builder.Services.AddSingleton<TicketsEmMemoria>();
builder.Services.AddScoped<IUsuarioAtual, UsuarioFixo>();
builder.Services.AddScoped<TicketService>();

var app = builder.Build();

// O AddProblemDetails só registra o formato. Quem escreve o corpo da resposta, na exceção não tratada
// e na rota inexistente, são estes dois.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

app.Run();
