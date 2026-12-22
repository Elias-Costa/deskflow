using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

public sealed record UsuarioResponse(Guid Id, string Nome, string Email, Perfil Perfil);
