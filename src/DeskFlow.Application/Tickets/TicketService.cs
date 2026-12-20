using DeskFlow.Application.Common;
using DeskFlow.Application.Usuarios;
using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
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

        return new TicketResponse(
            ticket.Id,
            ticket.Titulo,
            ticket.Descricao,
            ticket.Prioridade,
            ticket.Modulo,
            ticket.Status,
            Solicitante: CriarPessoaAtual(),
            Responsavel: null,
            ticket.AbertoEm,
            ticket.Prazo,
            ticket.ResolvidoEm,
            ticket.EstaAtrasado(agora),
            Comentarios: []);
    }

    public async Task<ListaDeTicketsResponse> ListarAsync(
        StatusTicket? status,
        Prioridade? prioridade,
        Modulo? modulo,
        string? busca,
        bool somenteAtrasados,
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken)
    {
        // Lido uma vez só, para que o filtro e o atraso de todos os itens falem do mesmo instante.
        var agora = relogio.GetUtcNow();

        var filtrados = TicketsVisiveis().AsNoTracking();

        if (status is not null)
        {
            filtrados = filtrados.Where(ticket => ticket.Status == status);
        }

        if (prioridade is not null)
        {
            filtrados = filtrados.Where(ticket => ticket.Prioridade == prioridade);
        }

        if (modulo is not null)
        {
            filtrados = filtrados.Where(ticket => ticket.Modulo == modulo);
        }

        if (!string.IsNullOrWhiteSpace(busca))
        {
            // Um espaço que veio junto ao colar o texto esconderia resultados sem explicação.
            var texto = busca.Trim();

            filtrados = filtrados.Where(ticket => ticket.Titulo.Contains(texto) || ticket.Descricao.Contains(texto));
        }

        if (somenteAtrasados)
        {
            filtrados = filtrados.Where(Ticket.AtrasadosEm(agora));
        }

        // Conta a mesma consulta que traz os itens: com outra, o total falaria de chamados que a lista não mostra.
        var total = await filtrados.CountAsync(cancellationToken);
        var totalPaginas = (int)Math.Ceiling(total / (double)tamanhoPagina);

        // Depois da última página, a conta do Skip nem é feita: com um número enorme ela estouraria o int, ficaria
        // negativa, e o SQL Server recusaria a consulta.
        if (pagina > totalPaginas)
        {
            return new ListaDeTicketsResponse([], total, pagina, tamanhoPagina, totalPaginas);
        }

        // O DefaultIfEmpty mantém na lista o chamado que ninguém assumiu: só com o join, ele sumiria.
        // O número desempata: sem ele, chamados com a mesma prioridade e o mesmo prazo poderiam trocar de lugar entre
        // uma página e outra, e um item apareceria duas vezes ou nenhuma (RF-04).
        var consulta =
            from ticket in filtrados
            join solicitante in contexto.Usuarios on ticket.SolicitanteId equals solicitante.Id
            join atendente in contexto.Usuarios on ticket.ResponsavelId equals (Guid?)atendente.Id into atendentes
            from responsavel in atendentes.DefaultIfEmpty()
            orderby ticket.Prioridade descending, ticket.Prazo, ticket.Id
            select new TicketResumoResponse(
                ticket.Id,
                ticket.Titulo,
                ticket.Status,
                ticket.Prioridade,
                new PessoaResponse(solicitante.Id, solicitante.Nome),
                responsavel == null ? null : new PessoaResponse(responsavel.Id, responsavel.Nome),
                ticket.Prazo,
                Ticket.EstaAtrasado(ticket.Status, ticket.Prazo, agora));

        var itens = await consulta
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(cancellationToken);

        return new ListaDeTicketsResponse(itens, total, pagina, tamanhoPagina, totalPaginas);
    }

    public async Task<TicketResponse> DetalharAsync(int id, CancellationToken cancellationToken)
    {
        var agora = relogio.GetUtcNow();

        // O DefaultIfEmpty mantém o chamado que ninguém assumiu: só com o join, ele pareceria não existir.
        // A chave desempata comentários do mesmo instante. É citada em texto porque só existe no banco: a classe Comentario
        // não a tem.
        var consulta =
            from ticket in TicketsVisiveis().AsNoTracking()
            where ticket.Id == id
            join solicitante in contexto.Usuarios on ticket.SolicitanteId equals solicitante.Id
            join atendente in contexto.Usuarios on ticket.ResponsavelId equals (Guid?)atendente.Id into atendentes
            from responsavel in atendentes.DefaultIfEmpty()
            select new TicketResponse(
                ticket.Id,
                ticket.Titulo,
                ticket.Descricao,
                ticket.Prioridade,
                ticket.Modulo,
                ticket.Status,
                new PessoaResponse(solicitante.Id, solicitante.Nome),
                responsavel == null ? null : new PessoaResponse(responsavel.Id, responsavel.Nome),
                ticket.AbertoEm,
                ticket.Prazo,
                ticket.ResolvidoEm,
                Ticket.EstaAtrasado(ticket.Status, ticket.Prazo, agora),
                (from comentario in ticket.Comentarios
                 join autor in contexto.Usuarios on comentario.AutorId equals autor.Id
                 orderby comentario.ComentadoEm, EF.Property<int>(comentario, "Id")
                 select new ComentarioResponse(
                     new PessoaResponse(autor.Id, autor.Nome),
                     comentario.Texto,
                     comentario.ComentadoEm)).ToList());

        return await consulta.SingleOrDefaultAsync(cancellationToken) ?? throw ChamadoNaoEncontrado();
    }

    public async Task AlterarStatusAsync(int id, AlterarStatusRequest request, CancellationToken cancellationToken)
    {
        // Antes da busca porque a recusa é do perfil, e não do chamado: depois dela, o cliente receberia 404 ou 403 conforme
        // o número.
        usuarioAtual.ExigirAtendente();

        var ticket = await BuscarAsync(id, cancellationToken);

        ticket.AlterarStatus(request.Status!.Value, relogio.GetUtcNow());

        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task AssumirAsync(int id, CancellationToken cancellationToken)
    {
        // Antes da busca pelo mesmo motivo de AlterarStatusAsync.
        usuarioAtual.ExigirAtendente();

        var ticket = await BuscarAsync(id, cancellationToken);

        ticket.Assumir(usuarioAtual.Id);

        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task<ComentarioResponse> ComentarAsync(
        int id, ComentarRequest request, CancellationToken cancellationToken)
    {
        // Os comentários que já existem não são carregados porque nenhuma regra depende deles.
        var ticket = await BuscarAsync(id, cancellationToken);

        var comentario = ticket.Comentar(usuarioAtual.Id, request.Texto!, relogio.GetUtcNow());

        await contexto.SaveChangesAsync(cancellationToken);

        return new ComentarioResponse(CriarPessoaAtual(), comentario.Texto, comentario.ComentadoEm);
    }

    // Todo chamado lido sai daqui (RN-07). O alheio fica fora da própria consulta, e por isso recebe a mesma resposta do
    // inexistente, sem que cada caso de uso precise se lembrar de conferir.
    private IQueryable<Ticket> TicketsVisiveis() =>
        usuarioAtual.Perfil.EhAtendente()
            ? contexto.Tickets
            : contexto.Tickets.Where(ticket => ticket.SolicitanteId == usuarioAtual.Id);

    // Para quem vai alterar: o chamado vem rastreado pelo EF Core, que por isso sabe o que gravar.
    private async Task<Ticket> BuscarAsync(int id, CancellationToken cancellationToken) =>
        await TicketsVisiveis().SingleOrDefaultAsync(ticket => ticket.Id == id, cancellationToken)
            ?? throw ChamadoNaoEncontrado();

    private static NaoEncontradoException ChamadoNaoEncontrado() => new("Chamado não encontrado.");

    // Só para quem acabou de abrir ou comentar, que é sempre o usuário atual: ler o nome do banco seria uma consulta à toa.
    private PessoaResponse CriarPessoaAtual() => new(usuarioAtual.Id, usuarioAtual.Nome);
}
