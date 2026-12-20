using DeskFlow.Api.Usuarios;
using DeskFlow.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace DeskFlow.IntegrationTests;

public class CargaDeDesenvolvimentoTests
{
    [Fact]
    public async Task Subir_duas_vezes_em_desenvolvimento_deixa_um_usuario_de_cada_perfil()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();

        await SubirApiAsync("Development", conexao);
        await SubirApiAsync("Development", conexao);

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);
        var usuarios = await contexto.Usuarios.ToListAsync();

        Assert.Equal(
            [Perfil.Cliente, Perfil.Agente, Perfil.Admin],
            usuarios.Select(usuario => usuario.Perfil).Order());

        // Os chamados abertos pela API apontam para o usuário fixo, então ele precisa existir no banco com o mesmo Id.
        var usuarioFixo = new UsuarioFixo();
        var agente = usuarios.Single(usuario => usuario.Perfil == Perfil.Agente);
        Assert.Equal(usuarioFixo.Id, agente.Id);
        Assert.Equal(usuarioFixo.Nome, agente.Nome);
    }

    [Fact]
    public async Task Fora_de_desenvolvimento_a_api_nao_cria_nem_o_banco()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();

        await SubirApiAsync("Production", conexao);

        Assert.False(await SqlServerDeTeste.BancoExisteAsync(conexao));
    }

    private static async Task SubirApiAsync(string ambiente, string conexao)
    {
        await using var api = ApiComBanco.Criar(ambiente, conexao);

        // Criar a fábrica não inicia a API. Quem inicia é o primeiro cliente.
        using var cliente = api.CreateClient();
    }
}
