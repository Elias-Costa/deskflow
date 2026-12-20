using DeskFlow.Application.Usuarios;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DeskFlow.Infrastructure.Seguranca;

public sealed class HashDeSenha : IHashDeSenha
{
    // O padrão do pacote é 100 mil, e a OWASP indica 220 mil para este algoritmo, o PBKDF2 com SHA-512. O número vai dentro
    // de cada hash, então aumentá-lo não invalida as senhas já guardadas.
    private const int Iteracoes = 220_000;

    // O PasswordHasher pede um usuário em todo método, mas não o lê. No cadastro ele nem existe ainda, porque o
    // Usuario.Criar recebe o hash pronto.
    private static readonly object SemUsuario = new();

    private readonly PasswordHasher<object> hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = Iteracoes }));

    public string Gerar(string senha) => hasher.HashPassword(SemUsuario, senha);

    // Compara com Failed, e não com Success, porque a senha certa tem dois resultados: o outro, SuccessRehashNeeded, é o do
    // hash gerado com menos iterações do que as de hoje.
    public bool Conferir(string senha, string hash) =>
        hasher.VerifyHashedPassword(SemUsuario, hash, senha) != PasswordVerificationResult.Failed;
}
