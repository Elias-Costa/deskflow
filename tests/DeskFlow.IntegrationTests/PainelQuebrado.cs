using DeskFlow.Application.Painel;

namespace DeskFlow.IntegrationTests;

// Provoca um erro inesperado sem precisar de uma rota que só existisse para falhar.
public sealed class PainelQuebrado : IPainelConsulta
{
    public const string Mensagem = "Falha interna do painel.";

    public Task<PainelResponse> ConsultarAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException(Mensagem);
}
