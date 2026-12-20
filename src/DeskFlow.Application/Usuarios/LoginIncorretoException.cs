namespace DeskFlow.Application.Usuarios;

// A mensagem é fixa, e não um parâmetro, para que ninguém consiga dizer se o que errou foi o e-mail ou a senha (RF-02).
public sealed class LoginIncorretoException() : Exception("E-mail ou senha incorretos.");
