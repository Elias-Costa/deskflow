using System.Linq.Expressions;
using DeskFlow.Domain.Common;

namespace DeskFlow.Domain.Tickets;

public sealed class Ticket
{
    // A recusa fica ao lado dos destinos porque os dois dizem a mesma regra e precisam mudar juntos (RN-03).
    // Aberto não leva a Em atendimento aqui: só Assumir faz isso, para nunca haver atendimento sem responsável.
    private static readonly Dictionary<StatusTicket, (StatusTicket[] Destinos, string Recusa)> MudancasPermitidas = new()
    {
        [StatusTicket.Aberto] = (
            [StatusTicket.Fechado],
            "Um chamado aberto só pode ser assumido ou fechado."),
        [StatusTicket.EmAtendimento] = (
            [StatusTicket.AguardandoCliente, StatusTicket.Resolvido],
            "Um chamado em atendimento só pode passar a aguardar o cliente ou ser resolvido."),
        [StatusTicket.AguardandoCliente] = (
            [StatusTicket.EmAtendimento, StatusTicket.Resolvido],
            "Um chamado que aguarda o cliente só pode voltar ao atendimento ou ser resolvido."),
        [StatusTicket.Resolvido] = (
            [StatusTicket.Fechado, StatusTicket.EmAtendimento],
            "Um chamado resolvido só pode ser fechado ou reaberto."),
        [StatusTicket.Fechado] = (
            [],
            "Um chamado fechado não pode mais mudar de status."),
    };

    private readonly List<Comentario> _comentarios = [];
    private readonly List<TicketResolvido> _eventos = [];

    private Ticket(
        string titulo,
        string descricao,
        Prioridade prioridade,
        Modulo modulo,
        Guid solicitanteId,
        DateTimeOffset abertoEm,
        DateTimeOffset prazo)
    {
        Titulo = titulo;
        Descricao = descricao;
        Prioridade = prioridade;
        Modulo = modulo;
        SolicitanteId = solicitanteId;
        AbertoEm = abertoEm;
        Prazo = prazo;
        Status = StatusTicket.Aberto;
    }

    // Fica fora do construtor porque quem gera o número é o banco: até o chamado ser salvo, ele vale zero.
    public int Id { get; private set; }
    public string Titulo { get; private set; }
    public string Descricao { get; private set; }
    public Prioridade Prioridade { get; private set; }
    public Modulo Modulo { get; private set; }
    public StatusTicket Status { get; private set; }
    public Guid SolicitanteId { get; private set; }
    public Guid? ResponsavelId { get; private set; }
    public DateTimeOffset AbertoEm { get; private set; }
    public DateTimeOffset Prazo { get; private set; }
    public DateTimeOffset? ResolvidoEm { get; private set; }

    // Sem AsReadOnly, uma conversão para List devolveria a lista original e permitiria apagar comentários (RN-06).
    public IReadOnlyCollection<Comentario> Comentarios => _comentarios.AsReadOnly();

    // O chamado só registra o que aconteceu, e quem reage fica de fora dele (RF-10). Somente leitura pelo mesmo motivo dos
    // comentários: um evento acrescentado por fora anunciaria uma resolução que não aconteceu.
    public IReadOnlyCollection<TicketResolvido> Eventos => _eventos.AsReadOnly();

    public static Ticket Abrir(
        string titulo,
        string descricao,
        Prioridade prioridade,
        Modulo modulo,
        Guid solicitanteId,
        DateTimeOffset agora)
    {
        if (string.IsNullOrWhiteSpace(titulo))
        {
            throw new DomainException("O título é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(descricao))
        {
            throw new DomainException("A descrição é obrigatória.");
        }

        // O compilador aceita qualquer número convertido para o enum, então a conferência é feita aqui.
        if (!Enum.IsDefined(modulo))
        {
            throw new ArgumentOutOfRangeException(nameof(modulo), modulo, "Módulo inexistente.");
        }

        // Não é DomainException porque quem informa o Id é o sistema: se ele vem vazio, o defeito é do código, e não da pessoa.
        ArgumentOutOfRangeException.ThrowIfEqual(solicitanteId, Guid.Empty);

        var prazo = agora + Sla.Para(prioridade);

        return new Ticket(titulo.Trim(), descricao.Trim(), prioridade, modulo, solicitanteId, agora, prazo);
    }

    public void Assumir(Guid atendenteId)
    {
        // Um Id vazio contaria como responsável, e o chamado ficaria em atendimento sem ninguém cuidando dele (RN-03).
        ArgumentOutOfRangeException.ThrowIfEqual(atendenteId, Guid.Empty);

        if (Status is StatusTicket.Resolvido or StatusTicket.Fechado)
        {
            throw new DomainException("Não é possível assumir um chamado resolvido ou fechado.");
        }

        ResponsavelId = atendenteId;

        // Trocar o responsável não responde pelo cliente: o chamado que o aguarda continua aguardando (RN-04).
        if (Status == StatusTicket.Aberto)
        {
            Status = StatusTicket.EmAtendimento;
        }
    }

    public void AlterarStatus(StatusTicket novoStatus, DateTimeOffset agora)
    {
        // Sem esta conferência, um número que não é status sairia como regra violada, e não como defeito do sistema.
        if (!Enum.IsDefined(novoStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(novoStatus), novoStatus, "Status inexistente.");
        }

        var (destinos, recusa) = MudancasPermitidas[Status];

        if (!destinos.Contains(novoStatus))
        {
            throw new DomainException(recusa);
        }

        Status = novoStatus;

        if (novoStatus == StatusTicket.Resolvido)
        {
            ResolvidoEm = agora;
            _eventos.Add(new TicketResolvido(Id, agora));
        }

        // Fechar não passa por aqui de propósito: só um chamado que volta ao atendimento deixa de ter resolução (RN-05).
        if (novoStatus == StatusTicket.EmAtendimento)
        {
            ResolvidoEm = null;
        }
    }

    public Comentario Comentar(Guid autorId, string texto, DateTimeOffset agora)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(autorId, Guid.Empty);

        if (Status == StatusTicket.Fechado)
        {
            throw new DomainException("Um chamado fechado não recebe comentários.");
        }

        if (string.IsNullOrWhiteSpace(texto))
        {
            throw new DomainException("O comentário não pode ser vazio.");
        }

        var comentario = new Comentario(autorId, texto.Trim(), agora);
        _comentarios.Add(comentario);

        return comentario;
    }

    // Quem publica limpa a lista, para que o mesmo evento não seja tratado duas vezes.
    public void LimparEventos()
    {
        _eventos.Clear();
    }

    // O atraso é calculado, e não guardado, porque muda com a passagem do tempo, sem ninguém mexer no chamado.
    // No instante exato do prazo ainda não há atraso, por isso a comparação é estrita (RN-02).
    public bool EstaAtrasado(DateTimeOffset agora)
    {
        return EstaAtrasado(Status, Prazo, agora);
    }

    // Recebe só o que a regra usa, para que uma consulta calcule o atraso sem carregar o chamado inteiro (RNF-08).
    public static bool EstaAtrasado(StatusTicket status, DateTimeOffset prazo, DateTimeOffset agora)
    {
        return agora > prazo && status is not (StatusTicket.Resolvido or StatusTicket.Fechado);
    }

    // A mesma regra de EstaAtrasado, e as duas precisam mudar juntas (RN-02). Existe porque um filtro roda no banco, e o
    // EF Core só traduz para SQL uma Expression, e não um método. O "is not" de cima não é aceito dentro de uma.
    // O SQL do painel, na PainelConsulta, repete a condição e também precisa mudar junto.
    public static Expression<Func<Ticket, bool>> AtrasadosEm(DateTimeOffset agora)
    {
        return ticket => agora > ticket.Prazo
            && ticket.Status != StatusTicket.Resolvido
            && ticket.Status != StatusTicket.Fechado;
    }
}
