namespace DeskFlow.IntegrationTests;

// Provoca um erro inesperado sem precisar de uma rota que só existisse para falhar.
public sealed class RelogioQuebrado : TimeProvider
{
    public const string Mensagem = "Falha interna do relógio.";

    public override DateTimeOffset GetUtcNow() => throw new InvalidOperationException(Mensagem);
}
