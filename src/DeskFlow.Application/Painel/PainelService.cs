using DeskFlow.Application.Usuarios;

namespace DeskFlow.Application.Painel;

// A permissão fica aqui, e não na consulta, para que trocar a forma de ler os números não mexa em quem pode vê-los (RF-09).
public sealed class PainelService(IPainelConsulta consulta, IUsuarioAtual usuarioAtual)
{
    public async Task<PainelResponse> ConsultarAsync(CancellationToken cancellationToken)
    {
        usuarioAtual.ExigirAtendente();

        return await consulta.ConsultarAsync(cancellationToken);
    }
}
