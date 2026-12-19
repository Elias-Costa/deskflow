namespace DeskFlow.IntegrationTests;

// Só anda quando o teste manda, para que o prazo esperado seja uma conta exata, e não "perto de agora".
public sealed class RelogioDeTeste(DateTimeOffset agora) : TimeProvider
{
    private DateTimeOffset _agora = agora;

    public override DateTimeOffset GetUtcNow() => _agora;

    public void Avancar(TimeSpan tempo) => _agora += tempo;
}
