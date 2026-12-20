using System.Net.Mail;
using DeskFlow.Domain.Common;

namespace DeskFlow.Domain.Usuarios;

// Não é o record posicional porque ele teria construtor público e deixaria trocar o valor com "with", sem conferir nada. Nem
// record struct, que sempre pode ser criado vazio com "default". Assim, todo Email que existe passou por Criar (RN-08).
public sealed record Email
{
    public const int TamanhoMaximo = 200;

    private Email(string valor)
    {
        Valor = valor;
    }

    public string Valor { get; }

    public static Email Criar(string texto)
    {
        if (!EhValido(texto))
        {
            throw new DomainException("O e-mail informado não é válido.");
        }

        return new Email(Normalizar(texto));
    }

    // Existe ao lado de Criar para quem precisa só da resposta, como a validação da entrada, sem tratar uma exceção.
    public static bool EhValido(string texto)
    {
        // O tamanho é contado depois da normalização, porque o limite vale para o texto que será guardado.
        var endereco = Normalizar(texto);

        // Em "Ana <ana@empresa.com>", o endereço que o MailAddress lê é só uma parte do texto. Exigir que os dois sejam iguais
        // é o que recusa nome, sinais e um segundo endereço junto (RN-08).
        return endereco.Length <= TamanhoMaximo
            && MailAddress.TryCreate(endereco, out var lido)
            && lido.Address == endereco;
    }

    // Invariant porque ToLower segue o idioma da máquina, e o mesmo e-mail poderia virar dois textos diferentes.
    private static string Normalizar(string texto) => texto.Trim().ToLowerInvariant();
}
