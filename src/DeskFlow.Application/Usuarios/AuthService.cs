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
}
