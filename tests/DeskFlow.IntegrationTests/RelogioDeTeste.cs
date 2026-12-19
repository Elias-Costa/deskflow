namespace DeskFlow.IntegrationTests;

// Parado num instante, para que o prazo esperado seja uma conta exata, e não "perto de agora".
public sealed class RelogioDeTeste(DateTimeOffset agora) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => agora;
}
