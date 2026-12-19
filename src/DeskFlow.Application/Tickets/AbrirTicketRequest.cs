using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

// Não tem solicitante de propósito: com ele aqui, qualquer um abriria chamado em nome de outra pessoa (RF-03).
public sealed record AbrirTicketRequest(string Titulo, string Descricao, Prioridade Prioridade, Modulo Modulo);
