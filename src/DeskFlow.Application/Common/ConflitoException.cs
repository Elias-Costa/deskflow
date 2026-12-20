namespace DeskFlow.Application.Common;

// Um tipo próprio permite responder "já existe" sem que o caso de uso conheça HTTP.
public sealed class ConflitoException(string message) : Exception(message);
