namespace DeskFlow.Domain.Usuarios;

public static class PerfilExtensions
{
    // A única definição de atendente. A policy da API e os casos de uso perguntam aqui, para que os dois nunca discordem.
    public static bool EhAtendente(this Perfil perfil) => perfil is Perfil.Agente or Perfil.Admin;

    // A única definição de quem gerencia perfis, pelo mesmo motivo (RN-09).
    public static bool EhAdmin(this Perfil perfil) => perfil is Perfil.Admin;
}
