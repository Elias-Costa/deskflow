using System.Text.Json;
using DeskFlow.Api.Json;
using DeskFlow.Domain.Tickets;

namespace DeskFlow.IntegrationTests;

public class EnumPeloNomeConverterTests
{
    private static readonly JsonSerializerOptions Opcoes = new()
    {
        Converters =
        {
            new EnumPeloNomeConverter<Prioridade>(),
            new EnumPeloNomeConverter<Modulo>(),
            new EnumPeloNomeConverter<StatusTicket>(),
        },
    };

    [Fact]
    public void Le_o_valor_pelo_nome_exato()
    {
        Assert.Equal(Prioridade.Alta, JsonSerializer.Deserialize<Prioridade>("\"Alta\"", Opcoes));
        Assert.Equal(Modulo.ReceituarioAgronomico, JsonSerializer.Deserialize<Modulo>("\"ReceituarioAgronomico\"", Opcoes));
        Assert.Equal(StatusTicket.EmAtendimento, JsonSerializer.Deserialize<StatusTicket>("\"EmAtendimento\"", Opcoes));
    }

    [Fact]
    public void Escreve_o_valor_pelo_nome()
    {
        Assert.Equal("\"Alta\"", JsonSerializer.Serialize(Prioridade.Alta, Opcoes));
        Assert.Equal("\"ReceituarioAgronomico\"", JsonSerializer.Serialize(Modulo.ReceituarioAgronomico, Opcoes));
        Assert.Equal("\"EmAtendimento\"", JsonSerializer.Serialize(StatusTicket.EmAtendimento, Opcoes));
    }

    [Theory]
    [InlineData("\"Urgente\"")]
    [InlineData("\"alta\"")]
    [InlineData("\"Baixa, Media\"")]
    [InlineData("2")]
    [InlineData("\"2\"")]
    public void Recusa_o_que_nao_e_um_nome_exato(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Prioridade>(json, Opcoes));
    }
}
