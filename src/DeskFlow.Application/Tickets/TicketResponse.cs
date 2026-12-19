using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

public sealed record TicketResponse(
    int Id,
    string Titulo,
    string Descricao,
    Prioridade Prioridade,
    Modulo Modulo,
    StatusTicket Status,
    PessoaResponse Solicitante,
    PessoaResponse? Responsavel,
    DateTimeOffset AbertoEm,
    DateTimeOffset Prazo,
    DateTimeOffset? ResolvidoEm,
    bool Atrasado,
    IReadOnlyList<ComentarioResponse> Comentarios);
