namespace DeskFlow.Api.Usuarios;

// O [Authorize] cita a policy pelo nome, em texto. Com a constante, um nome errado nem compila, em vez de virar erro 500.
public static class Politicas
{
    public const string Atendente = "Atendente";
    public const string Admin = "Admin";
}
