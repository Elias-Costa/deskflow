namespace DeskFlow.Domain.Usuarios;

// Começa em 1 para que o zero, valor padrão do enum, não passe por um perfil válido.
public enum Perfil
{
    Cliente = 1,
    Agente = 2,
    Admin = 3,
}
