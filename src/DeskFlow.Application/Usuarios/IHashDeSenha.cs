namespace DeskFlow.Application.Usuarios;

// Definida aqui para que os casos de uso guardem e confiram a senha sem conhecer o algoritmo, que é assunto da
// Infrastructure (RNF-01).
public interface IHashDeSenha
{
    string Gerar(string senha);

    // Existe porque gerar o hash outra vez e comparar os textos não serve: cada hash tem o seu salt (RNF-13).
    bool Conferir(string senha, string hash);
}
