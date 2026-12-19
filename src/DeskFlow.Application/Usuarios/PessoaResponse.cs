namespace DeskFlow.Application.Usuarios;

// Leva o Id além do nome porque duas pessoas podem ter o mesmo nome.
public sealed record PessoaResponse(Guid Id, string Nome);
