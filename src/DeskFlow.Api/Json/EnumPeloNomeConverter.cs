using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeskFlow.Api.Json;

// O conversor padrão do .NET não serve aqui: ele aceita uma lista separada por vírgula e combina os números,
// e "Baixa, Media" abriria um chamado com prioridade Alta.
public sealed class EnumPeloNomeConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var nome = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;

        // O nome é conferido antes porque o Enum.Parse também aceita número e lista separada por vírgula.
        if (nome is null || !Enum.GetNames<TEnum>().Contains(nome))
        {
            // Sem um texto próprio, o .NET escreveria um com o nome da classe, e ele chegaria à resposta.
            throw new JsonException("O valor informado não é uma das opções aceitas.");
        }

        return Enum.Parse<TEnum>(nome);
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
