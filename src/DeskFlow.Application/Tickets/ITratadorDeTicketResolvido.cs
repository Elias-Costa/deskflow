using DeskFlow.Domain.Tickets;

namespace DeskFlow.Application.Tickets;

// Quem reage à resolução, chamado só depois que ela foi salva (RF-10). É uma interface para que os testes ponham outro tratador
// no lugar do verdadeiro.
public interface ITratadorDeTicketResolvido
{
    void Tratar(TicketResolvido evento);
}
