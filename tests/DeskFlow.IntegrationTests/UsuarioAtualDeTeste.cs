using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Usuarios;

namespace DeskFlow.IntegrationTests;

// Diz ao caso de uso quem é a pessoa sem passar pelo token, para conferir a permissão dele separada da policy.
public sealed class UsuarioAtualDeTeste(Usuario usuario) : IUsuarioAtual
{
    public Guid Id => usuario.Id;
    public string Nome => usuario.Nome;
    public Perfil Perfil => usuario.Perfil;
}
