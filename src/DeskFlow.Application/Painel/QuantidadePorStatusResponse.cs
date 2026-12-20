using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Painel;

public sealed record QuantidadePorStatusResponse(StatusTicket Status, int Quantidade);
