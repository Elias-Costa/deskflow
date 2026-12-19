var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();

var app = builder.Build();

// O AddProblemDetails só registra o formato. Quem escreve o corpo da resposta, na exceção não tratada
// e na rota inexistente, são estes dois.
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapControllers();

app.Run();
