using DeskFlow.Application.Usuarios;

namespace DeskFlow.Api.Usuarios;

// Provisório: enquanto não há login, toda requisição é da mesma pessoa.
public sealed class UsuarioFixo : IUsuarioAtual
{
    // Constante, e não Guid.NewGuid(), porque a classe é criada a cada requisição, e a pessoa precisa ser a mesma em todas.
    public Guid Id { get; } = new("5f0c8f5e-3b0a-4d55-9d0e-6a1f2c7b8e41");

    public string Nome => "Ana Souza";
}
