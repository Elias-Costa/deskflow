// node --test .claude/hooks/
//
// O teste monta um repositório descartável com uma cópia dos hooks: a raiz do projeto sai do
// caminho do hook, então a regra das migrations é provada sem tocar no git deste projeto.
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { cpSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { dirname, join } from "node:path";
import test, { after } from "node:test";
import { fileURLToPath } from "node:url";

const origem = dirname(fileURLToPath(import.meta.url));
const raiz = mkdtempSync(join(tmpdir(), "deskflow-hook-"));
after(() => rmSync(raiz, { recursive: true, force: true }));

mkdirSync(join(raiz, ".claude"), { recursive: true });
cpSync(origem, join(raiz, ".claude", "hooks"), { recursive: true });

const MIGRATIONS = "src/DeskFlow.Infrastructure/Persistence/Migrations";
mkdirSync(join(raiz, MIGRATIONS), { recursive: true });
writeFileSync(join(raiz, MIGRATIONS, "20260101120000_Inicial.cs"), "// aplicada\n");
writeFileSync(join(raiz, MIGRATIONS, "AppDbContextModelSnapshot.cs"), "// snapshot\n");
for (const args of [
  ["init", "-q"], ["add", "-A"],
  ["-c", "user.name=t", "-c", "user.email=t@t", "-c", "commit.gpgsign=false", "commit", "-qm", "x"],
]) {
  assert.equal(spawnSync("git", ["-C", raiz, ...args]).status, 0);
}

function escrever(arquivo, conteudo, { ferramenta = "Write", desligado = "0" } = {}) {
  const tool_input = { file_path: join(raiz, arquivo) };
  tool_input[ferramenta === "Edit" ? "new_string" : "content"] = conteudo;
  return spawnSync(process.execPath, [join(raiz, ".claude", "hooks", "pre-write-guard.mjs")], {
    input: JSON.stringify({ tool_name: ferramenta, tool_input }),
    encoding: "utf8",
    env: { ...process.env, DESKFLOW_SKIP_HOOKS: desligado },
  });
}
const recusa = (arquivo, conteudo, opcoes) =>
  assert.equal(escrever(arquivo, conteudo, opcoes).status, 2, `${arquivo}: ${conteudo}`);
const libera = (arquivo, conteudo, opcoes) => {
  const r = escrever(arquivo, conteudo, opcoes);
  assert.equal(r.status, 0, `${arquivo}: ${conteudo}\n${r.stderr}`);
};

test("migration commitada é imutável; a nova e o snapshot passam", () => {
  recusa(`${MIGRATIONS}/20260101120000_Inicial.cs`, "// mexida");
  recusa(`${MIGRATIONS}/20260101120000_Inicial.cs`, "// mexida", { ferramenta: "Edit" });
  libera(`${MIGRATIONS}/20260202120000_NovaColuna.cs`, "// nova");
  libera(`${MIGRATIONS}/AppDbContextModelSnapshot.cs`, "// reescrito pelo EF");
});

test("recusa segredo em configuração", () => {
  recusa("src/DeskFlow.Api/appsettings.json", '{ "Jwt": { "Chave": "k3y-de-verdade-com-mais-de-32-caracteres" } }');
  recusa("src/DeskFlow.Api/appsettings.json", '{ "Default": "Server=localhost,1433;User Id=sa;Password=Forte!123;TrustServerCertificate=True" }');
  recusa("docker-compose.yml", 'MSSQL_SA_PASSWORD: "Forte!12345"');
  recusa("docker-compose.yml", "MSSQL_SA_PASSWORD: Forte!12345");
  recusa("docker-compose.yml", "Jwt__Chave: abcdefghijklmnopqrstuvwxyz123456");
});

test("recusa segredo em código", () => {
  recusa("src/DeskFlow.Api/Program.cs", 'var senha = "Forte!12345";');
  recusa("web/src/api/http.ts", "const apiKey = 'abcd1234efgh'");
  recusa("README.md", "-----BEGIN PRIVATE KEY-----");
  recusa("tests/x.cs", `var t = "ghp_${"a".repeat(30)}";`);
});

test("um placeholder antes não esconde o segredo depois", () => {
  recusa("docker-compose.yml", 'A_PASSWORD: "${SENHA}"\nB_PASSWORD: "Forte!12345"');
});

test("libera placeholder, ambiente, texto de tela e senha de mentira em teste", () => {
  libera("docker-compose.yml", "MSSQL_SA_PASSWORD: ${MSSQL_SA_PASSWORD:?defina no .env}");
  libera("docker-compose.yml", 'ConnectionStrings__Default: "Server=db;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True"');
  libera(".env.example", "MSSQL_SA_PASSWORD=sua-senha-aqui");
  libera("src/DeskFlow.Api/appsettings.json", '{ "Jwt": { "Emissor": "deskflow-api", "Chave": "" } }');
  libera("src/DeskFlow.Application/Auth/AuthService.cs", "var hash = hasher.Gerar(request.Senha); Senha = request.Senha;");
  libera("web/src/views/LoginView.vue", '<input v-model="senha" type="password" autocomplete="current-password" /> const rotuloSenha = "Digite sua senha"');
  libera("tests/DeskFlow.IntegrationTests/LoginTests.cs", 'new { email = "a@b.com", senha = "Cliente@123" }');
  libera("src/DeskFlow.Api/DeskFlow.Api.http", '{ "email": "cliente@deskflow.dev", "senha": "Cliente@123" }');
  libera("docs/decisoes.md", "senha: `entre 8 e 100`, em senha = `PasswordHasher`");
});

test("a válvula de escape libera tudo", () => {
  libera("src/DeskFlow.Api/Program.cs", 'var senha = "Forte!12345";', { desligado: "1" });
});
