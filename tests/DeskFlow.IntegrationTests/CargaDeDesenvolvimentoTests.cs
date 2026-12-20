using DeskFlow.Api.Usuarios;
using DeskFlow.Domain.Tickets;
using DeskFlow.Domain.Usuarios;
using DeskFlow.Infrastructure.Persistence;
using DeskFlow.Infrastructure.Seguranca;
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
    public async Task O_hash_de_cada_usuario_de_exemplo_confere_com_a_senha_de_exemplo()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();

        await SubirApiAsync("Development", conexao);

        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);
        var hashes = await contexto.Usuarios.Select(usuario => usuario.SenhaHash).ToListAsync();
        var hashDeSenha = new HashDeSenha();

        Assert.Equal(3, hashes.Count);
        Assert.All(
            hashes,
            hash => Assert.True(hashDeSenha.Conferir(CargaDeDesenvolvimento.SenhaDeExemplo, hash)));
    }

    [Fact]
    public async Task Subir_num_banco_novo_em_desenvolvimento_cria_chamados_variados()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();

        await SubirApiAsync("Development", conexao);

        var tickets = await LerTicketsAsync(conexao);

        Assert.InRange(tickets.Count, 12, int.MaxValue);
        Assert.Equal(
            Enum.GetValues<StatusTicket>(),
            tickets.Select(ticket => ticket.Status).Distinct().Order());
        Assert.Equal(
            Enum.GetValues<Prioridade>(),
            tickets.Select(ticket => ticket.Prioridade).Distinct().Order());
        Assert.NotEqual(1, tickets.Select(ticket => ticket.SolicitanteId).Distinct().Count());

        // O relógio de verdade porque é ele que a API usa aqui, e os exemplos são contados a partir dele.
        Assert.Contains(tickets, ticket => ticket.EstaAtrasado(TimeProvider.System.GetUtcNow()));
    }

    [Fact]
    public async Task Subir_de_novo_em_desenvolvimento_nao_repete_os_chamados()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();

        await SubirApiAsync("Development", conexao);
        var antes = await LerTicketsAsync(conexao);

        await SubirApiAsync("Development", conexao);
        var depois = await LerTicketsAsync(conexao);

        Assert.NotEmpty(antes);
        Assert.Equal(antes.Select(ticket => ticket.Id), depois.Select(ticket => ticket.Id));
    }

    // Um banco em que os usuários já existem, mas ninguém abriu chamado, também precisa dos exemplos.
    [Fact]
    public async Task Banco_com_usuarios_e_sem_chamados_ganha_os_exemplos()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();
        await SubirApiAsync("Development", conexao);
        await ApagarTicketsAsync(conexao);

        await SubirApiAsync("Development", conexao);

        Assert.NotEmpty(await LerTicketsAsync(conexao));
    }

    [Fact]
    public async Task Fora_de_desenvolvimento_a_api_nao_cria_nem_o_banco()
    {
        var conexao = await SqlServerDeTeste.ReservarBancoAsync();

        await SubirApiAsync("Production", conexao);

        Assert.False(await SqlServerDeTeste.BancoExisteAsync(conexao));
    }

    private static async Task<List<Ticket>> LerTicketsAsync(string conexao)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        return await contexto.Tickets.AsNoTracking().OrderBy(ticket => ticket.Id).ToListAsync();
    }

    private static async Task ApagarTicketsAsync(string conexao)
    {
        await using var contexto = SqlServerDeTeste.CriarContexto(conexao);

        // Os comentários saem antes porque a chave estrangeira não deixa apagar um chamado que ainda os tem.
        await contexto.Set<Comentario>().ExecuteDeleteAsync();
        await contexto.Tickets.ExecuteDeleteAsync();
    }

    private static async Task SubirApiAsync(string ambiente, string conexao)
    {
        await using var api = ApiComBanco.Criar(ambiente, conexao);

        // Criar a fábrica não inicia a API. Quem inicia é o primeiro cliente.
        using var cliente = api.CreateClient();
    }
}
