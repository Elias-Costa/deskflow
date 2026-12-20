namespace DeskFlow.Application.Painel;

// Separada do IAppDbContext para que a forma de ler os números possa mudar sem mexer em quem os mostra (RNF-06).
public interface IPainelConsulta
{
    Task<PainelResponse> ConsultarAsync(CancellationToken cancellationToken);
}
