using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

public sealed record AcessoResponse(string Token, Guid Id, string Nome, Perfil Perfil);
