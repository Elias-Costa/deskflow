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

    public ListaDeTicketsResponse Listar(int pagina, int tamanhoPagina)
    {
        // Lido uma vez só, para que o atraso de todos os itens fale do mesmo instante.
        var agora = relogio.GetUtcNow();

        // O número desempata: sem ele, chamados com a mesma prioridade e o mesmo prazo poderiam trocar de lugar entre
        // uma página e outra, e um item apareceria duas vezes ou nenhuma (RF-04).
        var ordenados = tickets.Listar()
            .OrderByDescending(item => item.Ticket.Prioridade)
            .ThenBy(item => item.Ticket.Prazo)
            .ThenBy(item => item.Numero)
            .ToList();

        var totalPaginas = (int)Math.Ceiling(ordenados.Count / (double)tamanhoPagina);

        // Depois da última página, a conta do Skip nem é feita: com um número enorme ela estouraria o int, ficaria
        // negativa e devolveria a primeira página.
        var itens = pagina > totalPaginas
            ? []
            : ordenados
                .Skip((pagina - 1) * tamanhoPagina)
                .Take(tamanhoPagina)
                .Select(item => CriarResumo(item.Numero, item.Ticket, agora))
                .ToList();

        return new ListaDeTicketsResponse(itens, ordenados.Count, pagina, tamanhoPagina, totalPaginas);
    }

    public TicketResponse Detalhar(int id)
    {
        var ticket = Buscar(id);

        return CriarResposta(id, ticket, relogio.GetUtcNow());
    }

    public void AlterarStatus(int id, AlterarStatusRequest request)
    {
        var ticket = Buscar(id);

        ticket.AlterarStatus(request.Status!.Value, relogio.GetUtcNow());
    }

    public void Assumir(int id)
    {
        var ticket = Buscar(id);

        ticket.Assumir(usuarioAtual.Id);
    }

    public ComentarioResponse Comentar(int id, ComentarRequest request)
    {
        var ticket = Buscar(id);

        var comentario = ticket.Comentar(usuarioAtual.Id, request.Texto!, relogio.GetUtcNow());

        return CriarComentario(comentario);
    }

    private Ticket Buscar(int id) =>
        tickets.Buscar(id) ?? throw new NaoEncontradoException("Chamado não encontrado.");

    private TicketResponse CriarResposta(int id, Ticket ticket, DateTimeOffset agora)
    {
        var comentarios = ticket.Comentarios
            .OrderBy(comentario => comentario.ComentadoEm)
            .Select(CriarComentario)
            .ToList();

        return new TicketResponse(
            id,
            ticket.Titulo,
            ticket.Descricao,
            ticket.Prioridade,
            ticket.Modulo,
            ticket.Status,
            Solicitante: CriarPessoa(ticket.SolicitanteId),
            Responsavel: CriarResponsavel(ticket),
            ticket.AbertoEm,
            ticket.Prazo,
            ticket.ResolvidoEm,
            ticket.EstaAtrasado(agora),
            comentarios);
    }

    private TicketResumoResponse CriarResumo(int id, Ticket ticket, DateTimeOffset agora) => new(
        id,
        ticket.Titulo,
        ticket.Status,
        ticket.Prioridade,
        Solicitante: CriarPessoa(ticket.SolicitanteId),
        Responsavel: CriarResponsavel(ticket),
        ticket.Prazo,
        ticket.EstaAtrasado(agora));

    private ComentarioResponse CriarComentario(Comentario comentario) =>
        new(CriarPessoa(comentario.AutorId), comentario.Texto, comentario.ComentadoEm);

    private PessoaResponse? CriarResponsavel(Ticket ticket) =>
        ticket.ResponsavelId is null ? null : CriarPessoa(ticket.ResponsavelId.Value);

    // Provisório: enquanto não há cadastro, o único nome conhecido é o do usuário atual.
    private PessoaResponse CriarPessoa(Guid id) => new(id, usuarioAtual.Nome);
}
