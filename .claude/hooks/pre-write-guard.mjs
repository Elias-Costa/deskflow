// PreToolUse(Write|Edit|MultiEdit|NotebookEdit): duas barreiras sobre o conteúdo escrito.
//  - migration do EF Core já commitada é imutável
//  - segredo (chave do JWT, senha do banco, token) nunca vai para o disco
import { relative, resolve, sep } from "node:path";
import { readPayload, block, allow, hooksDesligados, projectDir, git, temCommits } from "./lib.mjs";

if (hooksDesligados) allow();

const payload = await readPayload();
const entrada = payload?.tool_input ?? {};
const caminho = entrada.file_path ?? entrada.notebook_path ?? entrada.path;
if (!caminho) allow();

const rel = relative(projectDir, resolve(projectDir, caminho)).split(sep).join("/");

// Os próprios hooks contêm os padrões de busca: não se auto-bloqueiam.
if (rel.startsWith(".claude/hooks/")) allow();

// --- 1. Migration do EF Core já commitada ------------------------------------------------
// O AppDbContextModelSnapshot.cs fica de fora: o EF o reescreve a cada migration nova.
if (/(^|\/)Migrations\/\d{14}_[^/]+\.cs$/.test(rel) && temCommits()) {
  const versionado = git(["cat-file", "-e", `HEAD:${rel}`]).status === 0;
  if (versionado) {
    block(
      `\`${rel}\` é uma migration já commitada: é imutável.\n` +
      "Ela pode já ter rodado em algum banco, e o EF Core não a aplica de novo: a edição criaria\n" +
      "bancos diferentes a partir do mesmo código.\n\n" +
      "Crie uma migration nova com a correção (dotnet ef migrations add <Nome>)."
    );
  }
}

// --- 2. Segredo --------------------------------------------------------------------------
const trechos = [];
if (typeof entrada.content === "string") trechos.push(entrada.content);
if (typeof entrada.new_string === "string") trechos.push(entrada.new_string);
if (typeof entrada.new_source === "string") trechos.push(entrada.new_source);
if (Array.isArray(entrada.edits)) {
  for (const e of entrada.edits) if (typeof e?.new_string === "string") trechos.push(e.new_string);
}
if (!trechos.length) allow();

const CHAVES = String.raw`client[_.-]?secret|api[_.-]?key|apikey|secret[_.-]?key|secret|access[_.-]?token|refresh[_.-]?token|private[_.-]?key|jwt[_.:-]*(?:chave|key|secret)|password|passwd|senha|credential`;

const REGRAS = [
  { nome: "chave de acesso AWS", re: /\b(AKIA|ASIA)[0-9A-Z]{16}\b/ },
  { nome: "chave privada em PEM", re: /-----BEGIN (?:[A-Z ]+ )?PRIVATE KEY-----/ },
  { nome: "token do GitHub", re: /\bgh[pousr]_[A-Za-z0-9]{20,}\b/ },
  { nome: "credencial em URL de conexão", re: /\b[a-z][a-z0-9+.-]*:\/\/[^\s:/@]+:[^\s:/@]{6,}@/i },
  {
    nome: "segredo em connection string",
    re: /(?:Server|Data Source|Host|Database|Initial Catalog|User Id|Uid)\s*=[^\n]*?;\s*(?:Password|Pwd)\s*=\s*([^;"'\n]{4,})/i,
  },
  {
    nome: "segredo na chave do JWT",
    re: /"Chave"\s*:\s*"([^"\n]{8,})"/,
    somenteEm: /(^|\/)appsettings[^/]*\.json$/i,
  },
  {
    nome: "segredo atribuído no código",
    // A aspa opcional depois do nome cobre JSON, onde a chave também vem entre aspas.
    re: new RegExp(String.raw`(?:${CHAVES})["']?\s*[:=]\s*(['"\x60])([^'"\x60\n]{8,})\1`, "i"),
    // Teste usa senha de mentira, o arquivo .http usa só os usuários de demonstração, e em
    // Markdown o padrão casaria com explicação, não com vazamento. As outras regras valem neles.
    exceto: /^tests\/|\.spec\.ts$|\.test\.ts$|\.http$|\.md$/i,
  },
  {
    nome: "segredo em yaml/env",
    re: new RegExp(String.raw`^[^\n#]*(?:${CHAVES})\s*[:=]\s*([^\s'"#\n]{8,})\s*$`, "im"),
    // Só em arquivo de configuração. Em código, `Senha = request.Senha;` casaria.
    somenteEm: /\.(ya?ml|env|conf|ini|sh|cmd|ps1|toml)$|(^|\/)\.env/i,
  },
];

// Valores que claramente não são segredo: placeholder, injeção por ambiente, texto de tela.
const INOCENTES = new Set([
  "changeme", "change_me", "change-me", "password", "passwd", "secret", "example", "placeholder",
  "localhost", "undefined", "redacted", "obrigatorio", "current-password", "new-password",
]);

const inocente = (valor) => {
  const v = String(valor ?? "").trim().replace(/^['"\x60]|['"\x60]$/g, "");
  if (!v) return true;
  if (/[${}<>]/.test(v)) return true;               // ${VAR}, <coloque-aqui>, {{ }}
  if (/\s/.test(v)) return true;                    // frase de tela: "Digite sua senha"
  if (/^\*+$/.test(v)) return true;
  if (INOCENTES.has(v.toLowerCase())) return true;
  if (/^(seu|sua|your|my)[-_]/i.test(v)) return true;
  return false;
};

for (const trecho of trechos) {
  for (const regra of REGRAS) {
    if (regra.somenteEm && !regra.somenteEm.test(rel)) continue;
    if (regra.exceto && regra.exceto.test(rel)) continue;
    // Todas as ocorrências: um placeholder no começo não pode esconder um segredo mais abaixo.
    const global = new RegExp(regra.re.source, regra.re.flags.includes("g") ? regra.re.flags : regra.re.flags + "g");
    for (const m of trecho.matchAll(global)) {
      const valor = m[2] ?? m[1] ?? m[0];
      if (regra.nome.startsWith("segredo") && inocente(valor)) continue;
      const linha = trecho.slice(0, m.index).split("\n").length;
      block(
        `Possível ${regra.nome} na linha ${linha} do conteúdo destinado a \`${rel}\`.\n\n` +
        "Segredo não entra no repositório (RNF-15). Use user-secrets, variável de ambiente ou o .env:\n" +
        "    dotnet user-secrets set \"Jwt:Chave\" \"<valor>\" --project src/DeskFlow.Api\n" +
        "    MSSQL_SA_PASSWORD: ${MSSQL_SA_PASSWORD}\n\n" +
        "Se for mesmo um exemplo, escreva como placeholder (`${...}`, `sua-chave-aqui`)\n" +
        "ou avise o mantenedor, que pode abrir a sessão com DESKFLOW_SKIP_HOOKS=1."
      );
    }
  }
}

allow();
