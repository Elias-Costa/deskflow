using DeskFlow.Api.Json;
using DeskFlow.Domain.Tickets;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new EnumPeloNomeConverter<Prioridade>());
    options.JsonSerializerOptions.Converters.Add(new EnumPeloNomeConverter<Modulo>());
    options.JsonSerializerOptions.Converters.Add(new EnumPeloNomeConverter<StatusTicket>());
});
builder.Services.AddProblemDetails();

var app = builder.Build();

// O AddProblemDetails só registra o formato. Quem escreve o corpo da resposta, na exceção não tratada
// e na rota inexistente, são estes dois.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

app.Run();
