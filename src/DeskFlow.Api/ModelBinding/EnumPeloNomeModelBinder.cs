using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DeskFlow.Api.ModelBinding;

// O padrão do ASP.NET Core não serve aqui: ele aceita uma lista separada por vírgula e combina os números, e
// "?status=Aberto,EmAtendimento" filtraria por Aguardando cliente. O conversor de JSON só vale para o corpo.
public sealed class EnumPeloNomeModelBinder<TEnum> : IModelBinder
    where TEnum : struct, Enum
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var campo = bindingContext.ModelName;
        var valores = bindingContext.ValueProvider.GetValue(campo);

        // Sem resultado nem erro, o parâmetro fica nulo: ausente ou vazio, o filtro não foi pedido.
        if (valores.Length == 0 || (valores.Length == 1 && string.IsNullOrWhiteSpace(valores.FirstValue)))
        {
            return Task.CompletedTask;
        }

        // O nome é conferido antes porque o Enum.Parse também aceita número e lista separada por vírgula.
        if (valores.Length > 1 || !Enum.GetNames<TEnum>().Contains(valores.FirstValue))
        {
            var mensagens = bindingContext.ModelMetadata.ModelBindingMessageProvider;
            bindingContext.ModelState.TryAddModelError(
                campo, mensagens.NonPropertyAttemptedValueIsInvalidAccessor(valores.ToString()));

            return Task.CompletedTask;
        }

        bindingContext.Result = ModelBindingResult.Success(Enum.Parse<TEnum>(valores.FirstValue!));

        return Task.CompletedTask;
    }
}
