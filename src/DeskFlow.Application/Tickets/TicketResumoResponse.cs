using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

// Separado do detalhe para que a lista não carregue descrição e comentários, que a linha não mostra (RF-04).
public sealed record TicketResumoResponse(
    int Id,
    string Titulo,
    StatusTicket Status,
    Prioridade Prioridade,
    PessoaResponse Solicitante,
    PessoaResponse? Responsavel,
    DateTimeOffset Prazo,
    bool Atrasado);
