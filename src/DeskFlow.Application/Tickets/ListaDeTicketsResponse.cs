namespace DeskFlow.Application.Tickets;

public sealed record ListaDeTicketsResponse(
    IReadOnlyList<TicketResumoResponse> Itens,
    int Total,
    int Pagina,
    int TamanhoPagina,
    int TotalPaginas);
