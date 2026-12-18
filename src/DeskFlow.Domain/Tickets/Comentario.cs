namespace DeskFlow.Domain.Tickets;

public sealed class Comentario
{
    // Interno para que só o chamado crie comentários: criado por fora, ele pularia as regras de Ticket.Comentar (RN-06).
    internal Comentario(Guid autorId, string texto, DateTimeOffset comentadoEm)
    {
        AutorId = autorId;
        Texto = texto;
        ComentadoEm = comentadoEm;
    }

    public Guid AutorId { get; private set; }
    public string Texto { get; private set; }
    public DateTimeOffset ComentadoEm { get; private set; }
}
