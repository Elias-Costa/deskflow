using DeskFlow.Application.Common;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Application.Tickets;

public sealed class TicketService(IAppDbContext contexto, IUsuarioAtual usuarioAtual, TimeProvider relogio)
{
    public async Task<TicketResponse> AbrirAsync(AbrirTicketRequest request, CancellationToken cancellationToken)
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

        contexto.Tickets.Add(ticket);
        await contexto.SaveChangesAsync(cancellationToken);

        return CriarResposta(ticket, agora);
    }

    public async Task<ListaDeTicketsResponse> ListarAsync(
        int pagina, int tamanhoPagina, CancellationToken cancellationToken)
    {
        // Lido uma vez só, para que o atraso de todos os itens fale do mesmo instante.
        var agora = relogio.GetUtcNow();

        var total = await contexto.Tickets.CountAsync(cancellationToken);
        var totalPaginas = (int)Math.Ceiling(total / (double)tamanhoPagina);

        // Depois da última página, a conta do Skip nem é feita: com um número enorme ela estouraria o int, ficaria
        // negativa, e o SQL Server recusaria a consulta.
        if (pagina > totalPaginas)
        {
            return new ListaDeTicketsResponse([], total, pagina, tamanhoPagina, totalPaginas);
        }

        // O número desempata: sem ele, chamados com a mesma prioridade e o mesmo prazo poderiam trocar de lugar entre
        // uma página e outra, e um item apareceria duas vezes ou nenhuma (RF-04).
        var tickets = await contexto.Tickets
            .AsNoTracking()
            .OrderByDescending(ticket => ticket.Prioridade)
            .ThenBy(ticket => ticket.Prazo)
            .ThenBy(ticket => ticket.Id)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(cancellationToken);

        var itens = tickets.Select(ticket => CriarResumo(ticket, agora)).ToList();

        return new ListaDeTicketsResponse(itens, total, pagina, tamanhoPagina, totalPaginas);
    }

    public async Task<TicketResponse> DetalharAsync(int id, CancellationToken cancellationToken)
    {
        // A chave desempata comentários do mesmo instante. É citada em texto porque só existe no banco: a classe Comentario
        // não a tem.
        var consulta = contexto.Tickets
            .AsNoTracking()
            .Include(ticket => ticket.Comentarios
                .OrderBy(comentario => comentario.ComentadoEm)
                .ThenBy(comentario => EF.Property<int>(comentario, "Id")));

        var ticket = await BuscarAsync(consulta, id, cancellationToken);

        return CriarResposta(ticket, relogio.GetUtcNow());
    }

    public async Task AlterarStatusAsync(int id, AlterarStatusRequest request, CancellationToken cancellationToken)
    {
        var ticket = await BuscarAsync(contexto.Tickets, id, cancellationToken);

        ticket.AlterarStatus(request.Status!.Value, relogio.GetUtcNow());

        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task AssumirAsync(int id, CancellationToken cancellationToken)
    {
        var ticket = await BuscarAsync(contexto.Tickets, id, cancellationToken);

        ticket.Assumir(usuarioAtual.Id);

        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task<ComentarioResponse> ComentarAsync(
        int id, ComentarRequest request, CancellationToken cancellationToken)
    {
        // Os comentários que já existem não são carregados porque nenhuma regra depende deles.
        var ticket = await BuscarAsync(contexto.Tickets, id, cancellationToken);

        var comentario = ticket.Comentar(usuarioAtual.Id, request.Texto!, relogio.GetUtcNow());

        await contexto.SaveChangesAsync(cancellationToken);

        return CriarComentario(comentario);
    }

    // Recebe a consulta porque quem vai alterar precisa do chamado rastreado pelo EF Core, e quem só lê, não.
    private static async Task<Ticket> BuscarAsync(
        IQueryable<Ticket> consulta, int id, CancellationToken cancellationToken) =>
        await consulta.SingleOrDefaultAsync(ticket => ticket.Id == id, cancellationToken)
            ?? throw new NaoEncontradoException("Chamado não encontrado.");

    // Os comentários saem na ordem em que chegam: quem os busca já os traz ordenados.
    private TicketResponse CriarResposta(Ticket ticket, DateTimeOffset agora)
    {
        var comentarios = ticket.Comentarios.Select(CriarComentario).ToList();

        return new TicketResponse(
            ticket.Id,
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

    private TicketResumoResponse CriarResumo(Ticket ticket, DateTimeOffset agora) => new(
        ticket.Id,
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
