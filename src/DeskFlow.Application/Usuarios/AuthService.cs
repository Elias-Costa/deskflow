using DeskFlow.Application.Common;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Application.Usuarios;

public sealed class AuthService(IAppDbContext contexto, IHashDeSenha hashDeSenha, IGeradorDeToken geradorDeToken)
{
    public async Task<AcessoResponse> EntrarAsync(EntrarRequest request, CancellationToken cancellationToken)
    {
        // Os campos são anuláveis só para a validação da entrada notar a falta. Aqui, ela já recusou o que veio sem eles.
        // Um texto fora do formato não é o e-mail de ninguém, e recebe a mesma resposta de um e-mail que não existe (RF-02).
        if (!Email.EhValido(request.Email!))
        {
            throw new LoginIncorretoException();
        }

        var email = Email.Criar(request.Email!);

        // O usuário inteiro, com o hash, porque é aqui que a senha é conferida. Nenhuma outra consulta
        // de leitura pode trazê-lo (RNF-08).
        var usuario = await contexto.Usuarios
            .AsNoTracking()
            .SingleOrDefaultAsync(pessoa => pessoa.Email == email, cancellationToken);

        if (usuario is null || !hashDeSenha.Conferir(request.Senha!, usuario.SenhaHash))
        {
            throw new LoginIncorretoException();
        }

        return new AcessoResponse(geradorDeToken.Gerar(usuario), usuario.Id, usuario.Nome, usuario.Perfil);
    }

    public async Task<AcessoResponse> CadastrarAsync(CadastrarRequest request, CancellationToken cancellationToken)
    {
        // A validação da entrada já perguntou ao Email se o texto vale, então aqui ele não recusa.
        var email = Email.Criar(request.Email!);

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

        return new AcessoResponse(geradorDeToken.Gerar(usuario), usuario.Id, usuario.Nome, usuario.Perfil);
    }

    private async Task RecusarEmailRepetidoAsync(Email email, CancellationToken cancellationToken)
    {
        if (await contexto.Usuarios.AnyAsync(pessoa => pessoa.Email == email, cancellationToken))
        {
            throw new ConflitoException("Este e-mail já está cadastrado.");
        }
    }
}
