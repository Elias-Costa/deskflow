using DeskFlow.Domain.Common;

namespace DeskFlow.Domain.Usuarios;

public sealed class Usuario
{
    private Usuario(Guid id, string nome, string email, string senhaHash, Perfil perfil)
    {
        Id = id;
        Nome = nome;
        Email = email;
        SenhaHash = senhaHash;
        Perfil = perfil;
    }

    public Guid Id { get; private set; }
    public string Nome { get; private set; }
    public string Email { get; private set; }
    public string SenhaHash { get; private set; }
    public Perfil Perfil { get; private set; }

    // Recebe o hash pronto para que a senha em texto puro nunca chegue ao domínio (RNF-13).
    public static Usuario Criar(string nome, string email, string senhaHash, Perfil perfil)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new DomainException("O nome é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("O e-mail é obrigatório.");
        }

        // Não é DomainException porque quem gera o hash é o sistema: se ele falta, o defeito é do código, e não da pessoa.
        ArgumentException.ThrowIfNullOrWhiteSpace(senhaHash);

        // O compilador aceita qualquer número convertido para o enum, então a conferência é feita aqui.
        if (!Enum.IsDefined(perfil))
        {
            throw new ArgumentOutOfRangeException(nameof(perfil), perfil, "Perfil inexistente.");
        }

        // Invariant porque ToLower segue o idioma da máquina, e o mesmo e-mail poderia ser salvo de duas formas (RN-08).
        var emailNormalizado = email.Trim().ToLowerInvariant();

        return new Usuario(Guid.NewGuid(), nome.Trim(), emailNormalizado, senhaHash, perfil);
    }
}
