namespace DeskFlow.Application.Common;

// Um tipo próprio permite responder "sem permissão" sem que o caso de uso conheça HTTP.
public sealed class AcessoNegadoException() : Exception(Mensagem)
{
    // Pública porque a recusa da policy não lança exceção, e a pessoa precisa ler o mesmo texto nos dois casos.
    public const string Mensagem = "Você não tem permissão para fazer isso.";
}
