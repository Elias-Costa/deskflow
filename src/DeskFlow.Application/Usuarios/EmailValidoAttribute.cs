using System.ComponentModel.DataAnnotations;
using DeskFlow.Domain.Usuarios;

namespace DeskFlow.Application.Usuarios;

// Pergunta ao Email em vez de ter uma regra própria, para que o formato aceito na entrada seja o mesmo que o domínio aceita
// ao criar o e-mail (RN-08).
public sealed class EmailValidoAttribute : ValidationAttribute
{
    public override bool IsValid(object? value)
    {
        if (value is null)
        {
            return true;
        }

        if (value is not string texto)
        {
            return false;
        }

        // O vazio e o comprido demais já têm a mensagem do obrigatório e a do tamanho. O Email também os recusa, e
        // repassar a resposta dele daria duas mensagens para o mesmo erro.
        var semEspacos = texto.Trim();
        if (semEspacos.Length == 0 || semEspacos.Length > Email.TamanhoMaximo)
        {
            return true;
        }

        return Email.EhValido(texto);
    }
}
