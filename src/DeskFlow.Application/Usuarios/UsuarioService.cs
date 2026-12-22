using DeskFlow.Application.Common;
using DeskFlow.Domain.Usuarios;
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

    public async Task AlterarPerfilAsync(Guid id, AlterarPerfilRequest request, CancellationToken cancellationToken)
    {
        // Antes da busca porque a recusa é de quem pede: depois dela, a resposta diria a quem não é admin se a pessoa existe.
        usuarioAtual.ExigirAdmin();
        await ExigirAdminNoBancoAsync(cancellationToken);

        // O usuário inteiro, com o hash, porque a regra fica no domínio, e o EF Core só entrega a entidade completa.
        var usuario = await contexto.Usuarios.SingleOrDefaultAsync(pessoa => pessoa.Id == id, cancellationToken)
            ?? throw new NaoEncontradoException("Usuário não encontrado.");

        usuario.AlterarPerfil(request.Perfil!.Value, usuarioAtual.Id);

        await contexto.SaveChangesAsync(cancellationToken);
    }

    // O token de um admin rebaixado vale até vencer. Nesse tempo, ele poderia rebaixar quem o rebaixou, e o sistema ficaria
    // sem admin (RN-09).
    private async Task ExigirAdminNoBancoAsync(CancellationToken cancellationToken)
    {
        // Quem não está no banco vem como zero, que não é perfil nenhum, e por isso também é recusado.
        var perfil = await contexto.Usuarios
            .Where(pessoa => pessoa.Id == usuarioAtual.Id)
            .Select(pessoa => pessoa.Perfil)
            .SingleOrDefaultAsync(cancellationToken);

        if (!perfil.EhAdmin())
        {
            throw new AcessoNegadoException();
        }
    }
}
