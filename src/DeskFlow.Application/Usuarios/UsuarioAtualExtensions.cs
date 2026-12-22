using DeskFlow.Application.Common;
using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

public static class UsuarioAtualExtensions
{
    // A policy do controller já barra o cliente. Esta segunda verificação vale para a rota em que alguém a esquecer.
    public static void ExigirAtendente(this IUsuarioAtual usuarioAtual)
    {
        if (!usuarioAtual.Perfil.EhAtendente())
        {
            throw new AcessoNegadoException();
        }
    }

    // Repete a policy de admin pelo mesmo motivo.
    public static void ExigirAdmin(this IUsuarioAtual usuarioAtual)
    {
        if (!usuarioAtual.Perfil.EhAdmin())
        {
            throw new AcessoNegadoException();
        }
    }
}
