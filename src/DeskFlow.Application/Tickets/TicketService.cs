using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

public sealed class TicketService(TicketsEmMemoria tickets, IUsuarioAtual usuarioAtual, TimeProvider relogio)
{
    public TicketResponse Abrir(AbrirTicketRequest request)
    {
        // Lido uma vez só, para que a abertura e o atraso da resposta falem do mesmo instante.
        var agora = relogio.GetUtcNow();

        var ticket = Ticket.Abrir(
            request.Titulo, request.Descricao, request.Prioridade, request.Modulo, usuarioAtual.Id, agora);

        var id = tickets.Adicionar(ticket);

        return new TicketResponse(
            id,
            ticket.Titulo,
            ticket.Descricao,
            ticket.Prioridade,
            ticket.Modulo,
            ticket.Status,
            Solicitante: new PessoaResponse(usuarioAtual.Id, usuarioAtual.Nome),
            // Todo chamado nasce sem responsável: só há um depois que alguém o assume (RN-04).
            Responsavel: null,
            ticket.AbertoEm,
            ticket.Prazo,
            ticket.ResolvidoEm,
            ticket.EstaAtrasado(agora));
    }
}
