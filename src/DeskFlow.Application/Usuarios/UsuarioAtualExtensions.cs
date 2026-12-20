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
}
