namespace DeskFlow.Domain.Tickets;

// Os números crescem com a urgência porque a lista de chamados ordena por eles (RF-04).
// Começam em 1 para que o zero, valor padrão do enum, não passe por uma prioridade válida.
public enum Prioridade
{
    Baixa = 1,
    Media = 2,
    Alta = 3,
    Critica = 4,
}

// Começa em 1 para que o zero, valor padrão do enum, não passe por um módulo válido.
// "Outro" existe porque o módulo é obrigatório, e nem todo pedido é de uma área (RF-03).
public enum Modulo
{
    Vendas = 1,
    Estoque = 2,
    Fiscal = 3,
    Financeiro = 4,
    ReceituarioAgronomico = 5,
    Outro = 6,
}

// Começa em 1 para que o zero, valor padrão do enum, não passe por um status válido.
public enum StatusTicket
{
    Aberto = 1,
    EmAtendimento = 2,
    AguardandoCliente = 3,
    Resolvido = 4,
    Fechado = 5,
}

public static class Sla
{
    public static TimeSpan Para(Prioridade prioridade) => prioridade switch
    {
        Prioridade.Critica => TimeSpan.FromHours(4),
        Prioridade.Alta => TimeSpan.FromHours(8),
        Prioridade.Media => TimeSpan.FromHours(24),
        Prioridade.Baixa => TimeSpan.FromHours(72),
        _ => throw new ArgumentOutOfRangeException(nameof(prioridade), prioridade, "Prioridade inexistente."),
    };
}
