namespace DeskFlow.Domain.Tickets;

// Leva o número e o momento, e não o próprio chamado, porque registra um fato: se o chamado for reaberto depois, o evento
// continua dizendo quando ele foi resolvido (RF-10).
public sealed record TicketResolvido(int TicketId, DateTimeOffset ResolvidoEm);
