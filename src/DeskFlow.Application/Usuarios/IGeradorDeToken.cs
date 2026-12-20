using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

// Definida aqui para que o caso de uso entregue o token a quem entrou sem conhecer o formato nem a chave, que são assunto da
// Infrastructure (RNF-01).
public interface IGeradorDeToken
{
    string Gerar(Usuario usuario);
}
