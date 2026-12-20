using DeskFlow.Application.Common;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Application.Usuarios;

public sealed class AuthService(IAppDbContext contexto, IHashDeSenha hashDeSenha, IGeradorDeToken geradorDeToken)
{
    public async Task<AcessoResponse> EntrarAsync(EntrarRequest request, CancellationToken cancellationToken)
    {
        // Os campos são anuláveis só para a validação da entrada notar a falta. Aqui, ela já recusou o que veio sem eles.
        var email = Usuario.NormalizarEmail(request.Email!);

        // O usuário inteiro, com o hash, porque é aqui que a senha é conferida. Nenhuma outra consulta pode lê-lo (RNF-08).
        var usuario = await contexto.Usuarios
            .AsNoTracking()
            .SingleOrDefaultAsync(pessoa => pessoa.Email == email, cancellationToken);

        if (usuario is null || !hashDeSenha.Conferir(request.Senha!, usuario.SenhaHash))
        {
            throw new LoginIncorretoException();
        }

        return new AcessoResponse(geradorDeToken.Gerar(usuario), usuario.Nome, usuario.Perfil);
    }

    public async Task<AcessoResponse> CadastrarAsync(CadastrarRequest request, CancellationToken cancellationToken)
    {
        var email = Usuario.NormalizarEmail(request.Email!);

        await RecusarEmailRepetidoAsync(email, cancellationToken);

        // Sempre Cliente: quem se cadastra sozinho não escolhe o próprio perfil (RN-09).
        var usuario = Usuario.Criar(request.Nome!, email, hashDeSenha.Gerar(request.Senha!), Perfil.Cliente);

        contexto.Usuarios.Add(usuario);

        try
        {
            await contexto.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Dois cadastros simultâneos passam juntos pela primeira conferência, e é o índice único que recusa o segundo
            // (RN-08). Se o e-mail agora existe, o motivo foi esse. Se não existe, a falha é outra e segue como veio.
            await RecusarEmailRepetidoAsync(email, cancellationToken);

            throw;
        }

        return new AcessoResponse(geradorDeToken.Gerar(usuario), usuario.Nome, usuario.Perfil);
    }

    private async Task RecusarEmailRepetidoAsync(string email, CancellationToken cancellationToken)
    {
        if (await contexto.Usuarios.AnyAsync(pessoa => pessoa.Email == email, cancellationToken))
        {
            throw new ConflitoException("Este e-mail já está cadastrado.");
        }
    }
}
