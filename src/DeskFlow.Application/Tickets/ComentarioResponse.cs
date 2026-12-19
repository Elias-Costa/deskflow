using DeskFlow.Application.Usuarios;

namespace DeskFlow.Application.Tickets;

public sealed record ComentarioResponse(PessoaResponse Autor, string Texto, DateTimeOffset ComentadoEm);
