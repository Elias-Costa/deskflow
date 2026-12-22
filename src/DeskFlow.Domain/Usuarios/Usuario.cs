using DeskFlow.Domain.Common;

namespace DeskFlow.Domain.Usuarios;

public sealed class Usuario
{
    private Usuario(Guid id, string nome, Email email, string senhaHash, Perfil perfil)
    {
        Id = id;
        Nome = nome;
        Email = email;
        SenhaHash = senhaHash;
        Perfil = perfil;
    }

    public Guid Id { get; private set; }
    public string Nome { get; private set; }
    public Email Email { get; private set; }
    public string SenhaHash { get; private set; }
    public Perfil Perfil { get; private set; }

    // Recebe o hash pronto para que a senha em texto puro nunca chegue ao domínio (RNF-13).
    // O e-mail chega como Email, e não como texto, para que o compilador recuse um endereço que não foi conferido (RN-08).
    public static Usuario Criar(string nome, Email email, string senhaHash, Perfil perfil)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new DomainException("O nome é obrigatório.");
        }

        // Não é DomainException porque quem gera o hash é o sistema: se ele falta, o defeito é do código, e não da pessoa.
        ArgumentException.ThrowIfNullOrWhiteSpace(senhaHash);

        // O compilador aceita qualquer número convertido para o enum, então a conferência é feita aqui.
        if (!Enum.IsDefined(perfil))
        {
            throw new ArgumentOutOfRangeException(nameof(perfil), perfil, "Perfil inexistente.");
        }

        return new Usuario(Guid.NewGuid(), nome.Trim(), email, senhaHash, perfil);
    }

    public void AlterarPerfil(Perfil novoPerfil, Guid alteradoPorId)
    {
        if (!Enum.IsDefined(novoPerfil))
        {
            throw new ArgumentOutOfRangeException(nameof(novoPerfil), novoPerfil, "Perfil inexistente.");
        }

        // Um Id vazio nunca é igual ao da pessoa, e a recusa de alterar o próprio perfil deixaria de valer.
        ArgumentOutOfRangeException.ThrowIfEqual(alteradoPorId, Guid.Empty);

        // Vale mesmo quando o perfil pedido é o atual: ninguém altera o próprio, seja qual for o valor (RN-09).
        if (alteradoPorId == Id)
        {
            throw new DomainException("Você não pode alterar o próprio perfil.");
        }

        Perfil = novoPerfil;
    }
}
