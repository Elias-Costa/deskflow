using DeskFlow.Domain.Common;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.UnitTests.Tickets;

public class TicketTests
{
    private static readonly DateTimeOffset Agora = new(2026, 1, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid SolicitanteId = Guid.NewGuid();
    private static readonly Guid AtendenteId = Guid.NewGuid();

    [Fact]
    public void Chamado_nasce_aberto_e_sem_responsavel()
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(StatusTicket.Aberto, ticket.Status);
        Assert.Null(ticket.ResponsavelId);
    }

    [Fact]
    public void Chamado_guarda_a_prioridade_e_o_solicitante()
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(Prioridade.Media, ticket.Prioridade);
        Assert.Equal(SolicitanteId, ticket.SolicitanteId);
    }

    [Fact]
    public void Chamado_guarda_o_modulo()
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(Modulo.Fiscal, ticket.Modulo);
    }

    [Fact]
    public void Chamado_guarda_a_data_de_abertura()
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal(Agora, ticket.AbertoEm);
    }

    [Fact]
    public void Prazo_conta_a_partir_da_abertura()
    {
        var ticket = Ticket.Abrir(
            "Sistema fora do ar", "Ninguém consegue entrar.", Prioridade.Critica, Modulo.Outro, SolicitanteId, Agora);

        Assert.Equal(Agora.AddHours(4), ticket.Prazo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_abre_chamado_sem_titulo(string titulo)
    {
        Assert.Throws<DomainException>(
            () => Ticket.Abrir(
                titulo, "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_abre_chamado_sem_descricao(string descricao)
    {
        Assert.Throws<DomainException>(
            () => Ticket.Abrir(
                "Nota fiscal rejeitada", descricao, Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora));
    }

    [Fact]
    public void Nao_abre_chamado_com_prioridade_inexistente()
    {
        // Sem prioridade válida não há prazo, e um chamado sem prazo não pode existir.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Ticket.Abrir(
                "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", (Prioridade)0, Modulo.Fiscal, SolicitanteId, Agora));
    }

    // Zero é o valor de um enum que ninguém preencheu, e 99 é um número que chegou de fora sem conferência.
    [Theory]
    [InlineData((Modulo)0)]
    [InlineData((Modulo)99)]
    public void Nao_abre_chamado_com_modulo_inexistente(Modulo inexistente)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Ticket.Abrir(
                "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, inexistente, SolicitanteId, Agora));
    }

    [Fact]
    public void Nao_abre_chamado_sem_solicitante()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Ticket.Abrir(
                "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, Guid.Empty, Agora));
    }

    [Fact]
    public void Remove_os_espacos_das_pontas_do_titulo_e_da_descricao()
    {
        var ticket = Ticket.Abrir(
            "  Nota fiscal rejeitada  ", "  A venda de sementes não gera a nota.  ", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        Assert.Equal("Nota fiscal rejeitada", ticket.Titulo);
        Assert.Equal("A venda de sementes não gera a nota.", ticket.Descricao);
    }

    [Fact]
    public void Assumir_chamado_aberto_define_o_responsavel_e_inicia_o_atendimento()
    {
        var atendenteId = Guid.NewGuid();
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        ticket.Assumir(atendenteId);

        Assert.Equal(atendenteId, ticket.ResponsavelId);
        Assert.Equal(StatusTicket.EmAtendimento, ticket.Status);
    }

    [Fact]
    public void Assumir_chamado_em_atendimento_troca_so_o_responsavel()
    {
        var primeiroAtendenteId = Guid.NewGuid();
        var segundoAtendenteId = Guid.NewGuid();
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);
        ticket.Assumir(primeiroAtendenteId);

        ticket.Assumir(segundoAtendenteId);

        Assert.Equal(segundoAtendenteId, ticket.ResponsavelId);
        Assert.Equal(StatusTicket.EmAtendimento, ticket.Status);
    }

    [Fact]
    public void Assumir_chamado_que_aguarda_o_cliente_troca_so_o_responsavel()
    {
        var novoAtendenteId = Guid.NewGuid();
        var ticket = ChamadoEm(StatusTicket.AguardandoCliente);

        ticket.Assumir(novoAtendenteId);

        Assert.Equal(novoAtendenteId, ticket.ResponsavelId);
        Assert.Equal(StatusTicket.AguardandoCliente, ticket.Status);
    }

    [Theory]
    [InlineData(StatusTicket.Resolvido)]
    [InlineData(StatusTicket.Fechado)]
    public void Nao_permite_assumir_chamado_resolvido_ou_fechado(StatusTicket status)
    {
        var ticket = ChamadoEm(status);

        Assert.Throws<DomainException>(() => ticket.Assumir(Guid.NewGuid()));

        Assert.Equal(AtendenteId, ticket.ResponsavelId);
        Assert.Equal(status, ticket.Status);
    }

    [Fact]
    public void Nao_inicia_o_atendimento_sem_responsavel()
    {
        var ticket = ChamadoEm(StatusTicket.Aberto);

        Assert.Throws<ArgumentOutOfRangeException>(() => ticket.Assumir(Guid.Empty));

        Assert.Null(ticket.ResponsavelId);
        Assert.Equal(StatusTicket.Aberto, ticket.Status);
    }

    [Theory]
    [InlineData(StatusTicket.Aberto, StatusTicket.Fechado)]
    [InlineData(StatusTicket.EmAtendimento, StatusTicket.AguardandoCliente)]
    [InlineData(StatusTicket.EmAtendimento, StatusTicket.Resolvido)]
    [InlineData(StatusTicket.AguardandoCliente, StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.AguardandoCliente, StatusTicket.Resolvido)]
    [InlineData(StatusTicket.Resolvido, StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.Resolvido, StatusTicket.Fechado)]
    public void Permite_as_mudancas_de_status_do_fluxo(StatusTicket origem, StatusTicket destino)
    {
        var ticket = ChamadoEm(origem);

        ticket.AlterarStatus(destino, Agora);

        Assert.Equal(destino, ticket.Status);
    }

    [Theory]
    [InlineData(StatusTicket.Aberto, StatusTicket.Aberto)]
    [InlineData(StatusTicket.Aberto, StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.Aberto, StatusTicket.AguardandoCliente)]
    [InlineData(StatusTicket.Aberto, StatusTicket.Resolvido)]
    [InlineData(StatusTicket.EmAtendimento, StatusTicket.Aberto)]
    [InlineData(StatusTicket.EmAtendimento, StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.EmAtendimento, StatusTicket.Fechado)]
    [InlineData(StatusTicket.AguardandoCliente, StatusTicket.Aberto)]
    [InlineData(StatusTicket.AguardandoCliente, StatusTicket.AguardandoCliente)]
    [InlineData(StatusTicket.AguardandoCliente, StatusTicket.Fechado)]
    [InlineData(StatusTicket.Resolvido, StatusTicket.Aberto)]
    [InlineData(StatusTicket.Resolvido, StatusTicket.AguardandoCliente)]
    [InlineData(StatusTicket.Resolvido, StatusTicket.Resolvido)]
    [InlineData(StatusTicket.Fechado, StatusTicket.Aberto)]
    [InlineData(StatusTicket.Fechado, StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.Fechado, StatusTicket.AguardandoCliente)]
    [InlineData(StatusTicket.Fechado, StatusTicket.Resolvido)]
    [InlineData(StatusTicket.Fechado, StatusTicket.Fechado)]
    public void Recusa_as_mudancas_de_status_fora_do_fluxo(StatusTicket origem, StatusTicket destino)
    {
        var ticket = ChamadoEm(origem);

        Assert.Throws<DomainException>(() => ticket.AlterarStatus(destino, Agora));

        Assert.Equal(origem, ticket.Status);
    }

    [Theory]
    [InlineData(
        StatusTicket.Aberto, StatusTicket.EmAtendimento,
        "Um chamado aberto só pode ser assumido ou fechado.")]
    [InlineData(
        StatusTicket.EmAtendimento, StatusTicket.Fechado,
        "Um chamado em atendimento só pode passar a aguardar o cliente ou ser resolvido.")]
    [InlineData(
        StatusTicket.AguardandoCliente, StatusTicket.Fechado,
        "Um chamado que aguarda o cliente só pode voltar ao atendimento ou ser resolvido.")]
    [InlineData(
        StatusTicket.Resolvido, StatusTicket.AguardandoCliente,
        "Um chamado resolvido só pode ser fechado ou reaberto.")]
    [InlineData(
        StatusTicket.Fechado, StatusTicket.EmAtendimento,
        "Um chamado fechado não pode mais mudar de status.")]
    public void Recusa_explica_o_que_o_status_atual_permite(StatusTicket origem, StatusTicket destino, string mensagem)
    {
        var ticket = ChamadoEm(origem);

        var erro = Assert.Throws<DomainException>(() => ticket.AlterarStatus(destino, Agora));

        Assert.Equal(mensagem, erro.Message);
    }

    // Zero é o valor de um enum que ninguém preencheu, e 99 é um número que chegou de fora sem conferência.
    [Theory]
    [InlineData((StatusTicket)0)]
    [InlineData((StatusTicket)99)]
    public void Nao_muda_para_status_inexistente(StatusTicket inexistente)
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);

        Assert.Throws<ArgumentOutOfRangeException>(() => ticket.AlterarStatus(inexistente, Agora));

        Assert.Equal(StatusTicket.EmAtendimento, ticket.Status);
    }

    [Theory]
    [InlineData(StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.AguardandoCliente)]
    public void Resolver_guarda_a_data_da_resolucao(StatusTicket origem)
    {
        var ticket = ChamadoEm(origem);

        ticket.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(2));

        Assert.Equal(Agora.AddHours(2), ticket.ResolvidoEm);
    }

    [Fact]
    public void Reabrir_apaga_a_data_da_resolucao_e_mantem_o_responsavel_e_o_prazo()
    {
        var ticket = ChamadoEm(StatusTicket.Resolvido);

        // A reabertura acontece depois do prazo de 24 horas, para mostrar que ele não é recalculado.
        ticket.AlterarStatus(StatusTicket.EmAtendimento, Agora.AddHours(30));

        Assert.Null(ticket.ResolvidoEm);
        Assert.Equal(AtendenteId, ticket.ResponsavelId);
        Assert.Equal(Agora.AddHours(24), ticket.Prazo);
    }

    [Fact]
    public void Fechar_chamado_resolvido_mantem_a_data_da_resolucao()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);
        ticket.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(2));

        ticket.AlterarStatus(StatusTicket.Fechado, Agora.AddHours(5));

        Assert.Equal(Agora.AddHours(2), ticket.ResolvidoEm);
    }

    [Fact]
    public void Fechar_chamado_aberto_nao_cria_data_da_resolucao()
    {
        var ticket = ChamadoEm(StatusTicket.Aberto);

        ticket.AlterarStatus(StatusTicket.Fechado, Agora.AddHours(1));

        Assert.Null(ticket.ResolvidoEm);
    }

    // O número do chamado não é conferido aqui porque quem o gera é o banco, e fora dele o Id vale zero.
    [Theory]
    [InlineData(StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.AguardandoCliente)]
    public void Resolver_registra_o_evento_com_o_momento_da_resolucao(StatusTicket origem)
    {
        var ticket = ChamadoEm(origem);

        ticket.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(2));

        var evento = Assert.Single(ticket.Eventos);
        Assert.Equal(Agora.AddHours(2), evento.ResolvidoEm);
    }

    [Fact]
    public void Assumir_nao_registra_evento()
    {
        var ticket = ChamadoEm(StatusTicket.Aberto);

        ticket.Assumir(AtendenteId);

        Assert.Empty(ticket.Eventos);
    }

    // Os chamados que partem de Resolvido já trazem o evento da resolução, por isso a conferência é pela quantidade.
    [Theory]
    [InlineData(StatusTicket.Aberto, StatusTicket.Fechado)]
    [InlineData(StatusTicket.EmAtendimento, StatusTicket.AguardandoCliente)]
    [InlineData(StatusTicket.AguardandoCliente, StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.Resolvido, StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.Resolvido, StatusTicket.Fechado)]
    public void Mudanca_que_nao_resolve_nao_registra_evento(StatusTicket origem, StatusTicket destino)
    {
        var ticket = ChamadoEm(origem);
        var eventosAntes = ticket.Eventos.Count;

        ticket.AlterarStatus(destino, Agora.AddHours(1));

        Assert.Equal(eventosAntes, ticket.Eventos.Count);
    }

    [Theory]
    [InlineData(StatusTicket.Aberto)]
    [InlineData(StatusTicket.Resolvido)]
    [InlineData(StatusTicket.Fechado)]
    public void Resolucao_recusada_nao_registra_evento(StatusTicket origem)
    {
        var ticket = ChamadoEm(origem);
        var eventosAntes = ticket.Eventos.Count;

        Assert.Throws<DomainException>(() => ticket.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(1)));

        Assert.Equal(eventosAntes, ticket.Eventos.Count);
    }

    [Fact]
    public void Resolver_de_novo_depois_de_reabrir_registra_outro_evento()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);

        ticket.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(1));
        ticket.AlterarStatus(StatusTicket.EmAtendimento, Agora.AddHours(2));
        ticket.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(3));

        Assert.Equal([Agora.AddHours(1), Agora.AddHours(3)], ticket.Eventos.Select(evento => evento.ResolvidoEm));
    }

    [Fact]
    public void Limpar_os_eventos_esvazia_a_lista()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);
        ticket.AlterarStatus(StatusTicket.Resolvido, Agora.AddHours(1));

        ticket.LimparEventos();

        Assert.Empty(ticket.Eventos);
    }

    // A conversão imita quem tenta contornar o tipo somente leitura para registrar uma resolução que não aconteceu.
    [Fact]
    public void Nao_permite_acrescentar_evento_pela_lista()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);
        var lista = Assert.IsAssignableFrom<ICollection<TicketResolvido>>(ticket.Eventos);

        Assert.Throws<NotSupportedException>(() => lista.Add(new TicketResolvido(ticket.Id, Agora)));

        Assert.Empty(ticket.Eventos);
    }

    [Fact]
    public void Chamado_nao_esta_atrasado_antes_do_prazo()
    {
        var ticket = ChamadoEm(StatusTicket.Aberto);

        Assert.False(ticket.EstaAtrasado(ticket.Prazo.AddSeconds(-1)));
    }

    [Fact]
    public void Chamado_nao_esta_atrasado_no_instante_exato_do_prazo()
    {
        var ticket = ChamadoEm(StatusTicket.Aberto);

        Assert.False(ticket.EstaAtrasado(ticket.Prazo));
    }

    // Aguardar o cliente não pausa o prazo, por isso esse status também atrasa.
    [Theory]
    [InlineData(StatusTicket.Aberto)]
    [InlineData(StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.AguardandoCliente)]
    public void Chamado_sem_resolucao_esta_atrasado_depois_do_prazo(StatusTicket status)
    {
        var ticket = ChamadoEm(status);

        Assert.True(ticket.EstaAtrasado(ticket.Prazo.AddSeconds(1)));
    }

    [Theory]
    [InlineData(StatusTicket.Resolvido)]
    [InlineData(StatusTicket.Fechado)]
    public void Chamado_resolvido_ou_fechado_nunca_esta_atrasado(StatusTicket status)
    {
        var ticket = ChamadoEm(status);

        Assert.False(ticket.EstaAtrasado(ticket.Prazo.AddSeconds(1)));
    }

    [Fact]
    public void Chamado_resolvido_fora_do_prazo_deixa_de_estar_atrasado()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);

        ticket.AlterarStatus(StatusTicket.Resolvido, ticket.Prazo.AddHours(1));

        Assert.False(ticket.EstaAtrasado(ticket.Prazo.AddHours(2)));
    }

    [Fact]
    public void Chamado_reaberto_depois_do_prazo_ja_volta_atrasado()
    {
        var ticket = ChamadoEm(StatusTicket.Resolvido);
        var reabertoEm = ticket.Prazo.AddHours(1);

        ticket.AlterarStatus(StatusTicket.EmAtendimento, reabertoEm);

        Assert.True(ticket.EstaAtrasado(reabertoEm));
    }

    // A resposta esperada vai escrita em cada caso porque comparar só as formas entre si deixaria passar um erro comum a todas.
    [Theory]
    [InlineData(StatusTicket.Aberto, -1, false)]
    [InlineData(StatusTicket.Aberto, 0, false)]
    [InlineData(StatusTicket.Aberto, 1, true)]
    [InlineData(StatusTicket.EmAtendimento, -1, false)]
    [InlineData(StatusTicket.EmAtendimento, 0, false)]
    [InlineData(StatusTicket.EmAtendimento, 1, true)]
    [InlineData(StatusTicket.AguardandoCliente, -1, false)]
    [InlineData(StatusTicket.AguardandoCliente, 0, false)]
    [InlineData(StatusTicket.AguardandoCliente, 1, true)]
    [InlineData(StatusTicket.Resolvido, -1, false)]
    [InlineData(StatusTicket.Resolvido, 0, false)]
    [InlineData(StatusTicket.Resolvido, 1, false)]
    [InlineData(StatusTicket.Fechado, -1, false)]
    [InlineData(StatusTicket.Fechado, 0, false)]
    [InlineData(StatusTicket.Fechado, 1, false)]
    public void As_formas_da_regra_do_atraso_dao_a_mesma_resposta(
        StatusTicket status, int segundosDepoisDoPrazo, bool atrasado)
    {
        var ticket = ChamadoEm(status);
        var agora = ticket.Prazo.AddSeconds(segundosDepoisDoPrazo);

        var passaNoFiltro = Ticket.AtrasadosEm(agora).Compile();

        Assert.Equal(atrasado, ticket.EstaAtrasado(agora));
        Assert.Equal(atrasado, Ticket.EstaAtrasado(ticket.Status, ticket.Prazo, agora));
        Assert.Equal(atrasado, passaNoFiltro(ticket));
    }

    [Fact]
    public void Comentario_guarda_o_autor_o_texto_e_a_data()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);

        ticket.Comentar(AtendenteId, "Qual é o número da nota?", Agora.AddHours(1));

        var comentario = Assert.Single(ticket.Comentarios);
        Assert.Equal(AtendenteId, comentario.AutorId);
        Assert.Equal("Qual é o número da nota?", comentario.Texto);
        Assert.Equal(Agora.AddHours(1), comentario.ComentadoEm);
    }

    [Fact]
    public void Remove_os_espacos_das_pontas_do_comentario()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);

        ticket.Comentar(SolicitanteId, "  Segue o número da nota.  ", Agora);

        var comentario = Assert.Single(ticket.Comentarios);
        Assert.Equal("Segue o número da nota.", comentario.Texto);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nao_aceita_comentario_sem_texto(string texto)
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);

        Assert.Throws<DomainException>(() => ticket.Comentar(SolicitanteId, texto, Agora));

        Assert.Empty(ticket.Comentarios);
    }

    [Fact]
    public void Nao_aceita_comentario_sem_autor()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);

        Assert.Throws<ArgumentOutOfRangeException>(() => ticket.Comentar(Guid.Empty, "Segue o número da nota.", Agora));

        Assert.Empty(ticket.Comentarios);
    }

    [Theory]
    [InlineData(StatusTicket.Aberto)]
    [InlineData(StatusTicket.EmAtendimento)]
    [InlineData(StatusTicket.AguardandoCliente)]
    [InlineData(StatusTicket.Resolvido)]
    public void Permite_comentar_chamado_que_nao_esta_fechado(StatusTicket status)
    {
        var ticket = ChamadoEm(status);

        ticket.Comentar(SolicitanteId, "A nota saiu, obrigado.", Agora);

        Assert.Single(ticket.Comentarios);
        Assert.Equal(status, ticket.Status);
    }

    [Fact]
    public void Nao_permite_comentar_chamado_fechado()
    {
        var ticket = ChamadoEm(StatusTicket.Fechado);

        Assert.Throws<DomainException>(() => ticket.Comentar(SolicitanteId, "O erro voltou.", Agora));

        Assert.Empty(ticket.Comentarios);
    }

    // A conversão imita quem tenta contornar o tipo somente leitura para mexer na lista por fora do chamado.
    [Fact]
    public void Nao_permite_apagar_comentarios_pela_lista()
    {
        var ticket = ChamadoEm(StatusTicket.EmAtendimento);
        ticket.Comentar(SolicitanteId, "Segue a nota em anexo.", Agora);
        var lista = Assert.IsAssignableFrom<ICollection<Comentario>>(ticket.Comentarios);

        Assert.Throws<NotSupportedException>(() => lista.Clear());

        Assert.Single(ticket.Comentarios);
    }

    // Chega ao status pelos mesmos métodos que o sistema usa, porque o status não pode ser definido por fora.
    private static Ticket ChamadoEm(StatusTicket status)
    {
        var ticket = Ticket.Abrir(
            "Nota fiscal rejeitada", "A venda de sementes não gera a nota.", Prioridade.Media, Modulo.Fiscal, SolicitanteId, Agora);

        switch (status)
        {
            case StatusTicket.Aberto:
                break;
            case StatusTicket.EmAtendimento:
                ticket.Assumir(AtendenteId);
                break;
            case StatusTicket.AguardandoCliente:
                ticket.Assumir(AtendenteId);
                ticket.AlterarStatus(StatusTicket.AguardandoCliente, Agora);
                break;
            case StatusTicket.Resolvido:
                ticket.Assumir(AtendenteId);
                ticket.AlterarStatus(StatusTicket.Resolvido, Agora);
                break;
            case StatusTicket.Fechado:
                ticket.Assumir(AtendenteId);
                ticket.AlterarStatus(StatusTicket.Resolvido, Agora);
                ticket.AlterarStatus(StatusTicket.Fechado, Agora);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, "Status inexistente.");
        }

        return ticket;
    }
}
