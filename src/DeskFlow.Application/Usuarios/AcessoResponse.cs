using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

public sealed record AcessoResponse(string Token, string Nome, Perfil Perfil);
