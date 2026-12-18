namespace DeskFlow.Domain.Common;

// Um tipo próprio separa a regra de negócio violada, que a pessoa pode corrigir, de um defeito do sistema.
public sealed class DomainException(string message) : Exception(message);
