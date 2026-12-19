using DeskFlow.Application.Common;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

public sealed class TicketService(TicketsEmMemoria tickets, IUsuarioAtual usuarioAtual, TimeProvider relogio)
{
    public TicketResponse Abrir(AbrirTicketRequest request)
    {
        // Lido uma vez só, para que a abertura e o atraso da resposta falem do mesmo instante.
        var agora = relogio.GetUtcNow();

        // Os campos são anuláveis só para a validação da entrada notar a falta. Aqui, ela já recusou o que veio sem eles.
        var ticket = Ticket.Abrir(
            request.Titulo!,
            request.Descricao!,
            request.Prioridade!.Value,
            request.Modulo!.Value,
            usuarioAtual.Id,
            agora);

        var id = tickets.Adicionar(ticket);

        return CriarResposta(id, ticket, agora);
    }

    public TicketResponse Detalhar(int id)
    {
        var ticket = tickets.Buscar(id) ?? throw new NaoEncontradoException("Chamado não encontrado.");

        return CriarResposta(id, ticket, relogio.GetUtcNow());
    }

    private TicketResponse CriarResposta(int id, Ticket ticket, DateTimeOffset agora)
    {
        var comentarios = ticket.Comentarios
            .OrderBy(comentario => comentario.ComentadoEm)
            .Select(comentario => new ComentarioResponse(
                CriarPessoa(comentario.AutorId), comentario.Texto, comentario.ComentadoEm))
            .ToList();

        return new TicketResponse(
            id,
            ticket.Titulo,
            ticket.Descricao,
            ticket.Prioridade,
            ticket.Modulo,
            ticket.Status,
            Solicitante: CriarPessoa(ticket.SolicitanteId),
            Responsavel: ticket.ResponsavelId is null ? null : CriarPessoa(ticket.ResponsavelId.Value),
            ticket.AbertoEm,
            ticket.Prazo,
            ticket.ResolvidoEm,
            ticket.EstaAtrasado(agora),
            comentarios);
    }

    // Provisório: enquanto não há cadastro, o único nome conhecido é o do usuário atual.
    private PessoaResponse CriarPessoa(Guid id) => new(id, usuarioAtual.Nome);
}
