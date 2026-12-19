using System.Collections.Concurrent;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

// Uma instância só atende todas as requisições, e várias podem chegar ao mesmo tempo. Por isso o dicionário é o
// concorrente: o comum pode se corromper quando duas threads gravam juntas.
public sealed class TicketsEmMemoria
{
    private readonly ConcurrentDictionary<int, Ticket> _tickets = new();
    private int _ultimoNumero;

    public int Adicionar(Ticket ticket)
    {
        // Com ++, duas requisições poderiam ler o mesmo valor antes de somar, e as duas ficariam com o mesmo número.
        var numero = Interlocked.Increment(ref _ultimoNumero);

        _tickets[numero] = ticket;

        return numero;
    }

    public Ticket? Buscar(int numero) => _tickets.GetValueOrDefault(numero);

    // O número vai ao lado porque o chamado não o conhece: quem o gera é esta classe.
    // Devolve uma cópia para que um chamado aberto durante a consulta não mude o total no meio da conta.
    public IReadOnlyList<(int Numero, Ticket Ticket)> Listar() =>
        _tickets.Select(par => (par.Key, par.Value)).ToList();
}
