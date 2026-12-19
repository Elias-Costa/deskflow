namespace DeskFlow.Application.Common;

// Um tipo próprio permite responder "não existe" sem que o caso de uso conheça HTTP.
public sealed class NaoEncontradoException(string message) : Exception(message);
