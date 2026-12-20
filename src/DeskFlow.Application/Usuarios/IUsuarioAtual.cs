using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

// O caso de uso pergunta aqui quem está usando o sistema, para que a identidade nunca venha do corpo da requisição (RF-03).
public interface IUsuarioAtual
{
    Guid Id { get; }
    string Nome { get; }
    Perfil Perfil { get; }
}
