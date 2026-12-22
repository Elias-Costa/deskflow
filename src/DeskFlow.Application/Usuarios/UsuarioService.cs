using DeskFlow.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Application.Usuarios;

public sealed class UsuarioService(IAppDbContext contexto, IUsuarioAtual usuarioAtual)
{
    public async Task<List<UsuarioResponse>> ListarAsync(CancellationToken cancellationToken)
    {
        usuarioAtual.ExigirAdmin();

        // O Id desempata: sem ele, pessoas com o mesmo nome poderiam trocar de lugar entre uma consulta e outra.
        // Só estas colunas saem do banco, e por isso o hash da senha não é lido (RNF-08).
        // O Email.Valor só funciona aqui, no resultado, que é montado depois da leitura. Num filtro ou numa ordem, ele não
        // vira SQL, porque o banco conhece o Email inteiro, e não as propriedades dele.
        return await contexto.Usuarios
            .AsNoTracking()
            .OrderBy(usuario => usuario.Nome)
            .ThenBy(usuario => usuario.Id)
            .Select(usuario => new UsuarioResponse(usuario.Id, usuario.Nome, usuario.Email.Valor, usuario.Perfil))
            .ToListAsync(cancellationToken);
    }
}
