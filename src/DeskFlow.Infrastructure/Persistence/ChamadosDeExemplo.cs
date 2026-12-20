using DeskFlow.Domain.Tickets;

namespace DeskFlow.Infrastructure.Persistence;

// Os exemplos passam pelos métodos do Ticket, como um chamado de verdade: assim nenhum tem um estado que a regra proíbe.
// Os momentos são contados de agora para que haja sempre chamado no prazo e atrasado em um banco recém-criado.
internal static class ChamadosDeExemplo
{
    // Do mais antigo para o mais novo, para que os números dos chamados sigam a ordem de abertura.
    public static List<Ticket> Criar(Guid clienteId, Guid agenteId, Guid adminId, DateTimeOffset agora)
    {
        var descontoPorVolume = Ticket.Abrir(
            "Como cadastrar desconto por volume no pedido",
            "A revenda quer dar 5% de desconto acima de 100 sacas de semente de milho. Não achei onde configurar.",
            Prioridade.Media,
            Modulo.Vendas,
            clienteId,
            agora.AddDays(-10));
        descontoPorVolume.Assumir(agenteId);
        descontoPorVolume.Comentar(
            agenteId,
            "O desconto fica na tabela de preços, na aba Faixas de quantidade.",
            agora.AddDays(-10).AddHours(3));
        descontoPorVolume.Comentar(clienteId, "Funcionou, obrigado.", agora.AddDays(-10).AddHours(5));
        descontoPorVolume.AlterarStatus(StatusTicket.Resolvido, agora.AddDays(-10).AddHours(6));
        descontoPorVolume.AlterarStatus(StatusTicket.Fechado, agora.AddDays(-9));

        // Fechado direto, sem ninguém assumir: é o único caminho que termina sem responsável (RN-03).
        var pedidoRepetido = Ticket.Abrir(
            "Desconto por volume no pedido",
            "Preciso configurar o desconto por quantidade de sacas.",
            Prioridade.Baixa,
            Modulo.Outro,
            clienteId,
            agora.AddDays(-8));
        pedidoRepetido.Comentar(
            agenteId,
            "Este pedido já foi atendido em outro chamado. Vou fechar este.",
            agora.AddDays(-8).AddHours(1));
        pedidoRepetido.AlterarStatus(StatusTicket.Fechado, agora.AddDays(-8).AddHours(1));

        // Resolvido depois das 4 horas do prazo: mostra que a resolução tira o chamado dos atrasados (RN-02).
        var vendaDeBalcao = Ticket.Abrir(
            "Venda de balcão trava ao finalizar",
            "Ao finalizar a venda, a tela fica carregando e o pedido não é gravado. Há fila na loja.",
            Prioridade.Critica,
            Modulo.Vendas,
            clienteId,
            agora.AddDays(-3));
        vendaDeBalcao.Assumir(adminId);
        vendaDeBalcao.Comentar(
            adminId,
            "O erro acontece em pedidos com mais de 50 itens. A correção está em teste.",
            agora.AddDays(-3).AddHours(2));
        vendaDeBalcao.AlterarStatus(StatusTicket.Resolvido, agora.AddDays(-3).AddHours(9));

        var notaRejeitada = Ticket.Abrir(
            "Nota fiscal de sementes rejeitada",
            "A nota da venda de sementes de soja volta rejeitada por causa do NCM do produto.",
            Prioridade.Alta,
            Modulo.Fiscal,
            clienteId,
            agora.AddDays(-2));
        notaRejeitada.Assumir(agenteId);
        notaRejeitada.Comentar(
            agenteId,
            "O NCM estava desatualizado no cadastro do produto. Já corrigi, pode emitir de novo.",
            agora.AddDays(-2).AddHours(4));
        notaRejeitada.Comentar(clienteId, "A nota foi autorizada.", agora.AddDays(-2).AddHours(5));
        notaRejeitada.AlterarStatus(StatusTicket.Resolvido, agora.AddDays(-2).AddHours(5));

        var culturaAusente = Ticket.Abrir(
            "Cultura do sorgo não aparece na receita",
            "Uma cooperativa relatou que o sorgo não está na lista de culturas ao emitir a receita agronômica.",
            Prioridade.Media,
            Modulo.ReceituarioAgronomico,
            adminId,
            agora.AddHours(-40));
        culturaAusente.Assumir(agenteId);
        culturaAusente.AlterarStatus(StatusTicket.Resolvido, agora.AddHours(-22));

        // Reaberto depois do prazo, que não muda na reabertura: por isso volta já atrasado (RN-05).
        var boletoErrado = Ticket.Abrir(
            "Boleto gerado com vencimento errado",
            "O boleto do plano safra saiu com vencimento em 30 dias, e o combinado era depois da colheita.",
            Prioridade.Media,
            Modulo.Financeiro,
            clienteId,
            agora.AddHours(-30));
        boletoErrado.Assumir(agenteId);
        boletoErrado.AlterarStatus(StatusTicket.Resolvido, agora.AddHours(-20));
        boletoErrado.Comentar(clienteId, "O segundo boleto do mesmo pedido continua errado.", agora.AddHours(-3));
        boletoErrado.AlterarStatus(StatusTicket.EmAtendimento, agora.AddHours(-2));

        var treinamento = Ticket.Abrir(
            "Treinamento para usuário novo da fazenda",
            "Pedido feito por telefone: a pessoa contratada para o escritório precisa aprender a usar o sistema.",
            Prioridade.Baixa,
            Modulo.Outro,
            agenteId,
            agora.AddHours(-28));

        // Atrasado mesmo à espera do cliente: aguardar não pausa o prazo (RN-02).
        var importacaoDeLotes = Ticket.Abrir(
            "Importação de lotes de defensivos para na metade",
            "A planilha tem 300 lotes, mas só 140 entram no estoque. Nenhuma mensagem de erro aparece.",
            Prioridade.Alta,
            Modulo.Estoque,
            clienteId,
            agora.AddHours(-26));
        importacaoDeLotes.Assumir(adminId);
        importacaoDeLotes.Comentar(
            adminId,
            "Pode enviar a planilha usada na importação? Suspeito da validade de um dos lotes.",
            agora.AddHours(-24));
        importacaoDeLotes.AlterarStatus(StatusTicket.AguardandoCliente, agora.AddHours(-24));

        var receitaSemRegistro = Ticket.Abrir(
            "Receita sai sem o registro do responsável técnico",
            "A receita agronômica impressa mostra o nome do agrônomo, mas o campo do registro fica em branco.",
            Prioridade.Media,
            Modulo.ReceituarioAgronomico,
            clienteId,
            agora.AddHours(-10));
        receitaSemRegistro.Assumir(agenteId);
        receitaSemRegistro.Comentar(
            agenteId,
            "O registro está preenchido no cadastro do agrônomo?",
            agora.AddHours(-8));
        receitaSemRegistro.AlterarStatus(StatusTicket.AguardandoCliente, agora.AddHours(-8));

        var baixaEmDuplicidade = Ticket.Abrir(
            "Pagamento baixado duas vezes",
            "Uma revenda relatou que o mesmo pagamento aparece duas vezes no extrato do produtor.",
            Prioridade.Alta,
            Modulo.Financeiro,
            adminId,
            agora.AddHours(-9));

        var emissaoParada = Ticket.Abrir(
            "Emissão de notas parada na cooperativa",
            "Nenhuma nota é emitida desde cedo, e há caminhões carregados esperando para sair.",
            Prioridade.Critica,
            Modulo.Fiscal,
            clienteId,
            agora.AddHours(-6));
        emissaoParada.Assumir(agenteId);
        emissaoParada.Comentar(
            agenteId,
            "O certificado digital da cooperativa venceu. Estou ajudando a instalar o novo.",
            agora.AddHours(-5));
        emissaoParada.Comentar(clienteId, "O certificado novo deve chegar ainda hoje.", agora.AddHours(-4));

        var saldoDiferente = Ticket.Abrir(
            "Saldo de fertilizante diferente do estoque físico",
            "O sistema mostra 82 toneladas no silo, e a contagem deu 76.",
            Prioridade.Alta,
            Modulo.Estoque,
            clienteId,
            agora.AddHours(-3));
        saldoDiferente.Assumir(adminId);

        var tabelaDePrecos = Ticket.Abrir(
            "Tabela de preços da safra nova não aparece no pedido",
            "A tabela foi cadastrada ontem, mas o pedido ainda só oferece a da safra passada.",
            Prioridade.Media,
            Modulo.Vendas,
            clienteId,
            agora.AddHours(-2));

        var semAcesso = Ticket.Abrir(
            "Ninguém da revenda consegue entrar no sistema",
            "Todos os usuários da loja recebem erro ao entrar desde a abertura.",
            Prioridade.Critica,
            Modulo.Outro,
            clienteId,
            agora.AddHours(-1));

        return
        [
            descontoPorVolume,
            pedidoRepetido,
            vendaDeBalcao,
            notaRejeitada,
            culturaAusente,
            boletoErrado,
            treinamento,
            importacaoDeLotes,
            receitaSemRegistro,
            baixaEmDuplicidade,
            emissaoParada,
            saldoDiferente,
            tabelaDePrecos,
            semAcesso,
        ];
    }
}
