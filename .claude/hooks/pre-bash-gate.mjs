// PreToolUse(Bash|PowerShell): o agente não escreve no git nem no GitHub.
//
// Commit, push e toda operação que mexe no índice, no histórico, nos branches, na árvore de
// trabalho ou no remoto são do mantenedor, sem exceção (CLAUDE.md, seção "Git"). O índice e a
// árvore de trabalho guardam também o que ele ainda não commitou: um checkout, restore, reset ou
// stash do agente apagaria esse trabalho sem volta. Leitura continua livre.
//
// A palavra git é procurada em qualquer posição do trecho, não só no começo, para pegar também
// `xargs git add`, `env X=1 git commit` e `cmd /c git push`. O custo aceito é o falso positivo,
// como `echo git commit`: a mensagem explica e o agente reformula.
import { readPayload, block, allow, hooksDesligados } from "./lib.mjs";

/** Subcomandos do git que escrevem qualquer que seja o argumento. */
const GIT_SEMPRE_ESCREVE = new Set([
  "add", "am", "apply", "bisect", "checkout", "checkout-index", "cherry-pick", "citool", "clean",
  "commit", "fast-import", "filter-branch", "filter-repo", "gc", "gui", "maintenance", "merge",
  "merge-file", "mergetool", "mv", "prune", "pull", "push", "read-tree", "rebase", "replace",
  "reset", "restore", "revert", "rm", "send-email", "sparse-checkout", "stage", "switch",
  "symbolic-ref", "update-index", "update-ref",
]);

/** Opções globais do git que levam a palavra seguinte, como em `git -C pasta commit`. */
const GIT_OPCOES_COM_VALOR = new Set([
  "-C", "-c", "--git-dir", "--work-tree", "--namespace", "--super-prefix", "--config-env",
]);

// `git branch` e `git tag` só listam quando todo argumento é uma destas flags. Qualquer palavra
// solta, que seria o nome a criar, e qualquer outra flag (-d, -m, -c, -f, -u, -a em tag) contam
// como escrita. `git branch --list padrão` lê, mas é recusado junto, para a regra caber numa frase.
const LISTAGEM = new Set([
  "-a", "--all", "-r", "--remotes", "-v", "-vv", "--verbose", "-l", "--list", "--show-current",
  "--merged", "--no-merged", "--contains", "--no-contains", "-i", "--ignore-case", "--color",
  "--no-color", "--column", "--no-column", "--omit-empty", "--no-abbrev",
]);
const LISTAGEM_COM_VALOR =
  /^(?:--(?:sort|format|color|column|merged|no-merged|contains|no-contains|points-at|abbrev)=|-n\d*$)/;

// `git config` lê com uma destas flags ou com as ações get e list do git 2.46 em diante. Sem
// nenhuma delas, `git config chave valor` grava; `git config chave` sozinho lê, mas é recusado
// junto: com `--get` a leitura passa.
const CONFIG_LEITURA = new Set([
  "--get", "--get-all", "--get-regexp", "--get-urlmatch", "--get-color", "--get-colorbool",
  "--list", "-l",
]);
const CONFIG_ESCRITA = new Set([
  "--add", "--replace-all", "--unset", "--unset-all", "--rename-section", "--remove-section",
  "--edit", "-e",
]);

/** A primeira palavra que não é flag: a ação de `git remote add`, `git stash pop`... */
function primeiraPalavra(args) {
  return args.find((arg) => !arg.startsWith("-"));
}

function soListagem(args) {
  return args.every((arg) => LISTAGEM.has(arg) || LISTAGEM_COM_VALOR.test(arg));
}

/** Escreve quando há uma ação e ela não é uma das de leitura; sem ação, o comando só mostra. */
function acaoEscreve(args, ...leituras) {
  const acao = primeiraPalavra(args);
  return acao !== undefined && !leituras.includes(acao);
}

function stashEscreve(args) {
  // `git stash` sem ação é `git stash push`.
  const acao = primeiraPalavra(args);
  return acao !== "list" && acao !== "show";
}

function reflogEscreve(args) {
  const acao = primeiraPalavra(args);
  return acao === "expire" || acao === "delete" || acao === "drop";
}

function configEscreve(args) {
  const acao = primeiraPalavra(args);
  if (acao === "get" || acao === "list") return false;
  if (["set", "unset", "rename-section", "remove-section", "edit"].includes(acao)) return true;
  const temLeitura = args.some((arg) => CONFIG_LEITURA.has(arg));
  const temEscrita = args.some((arg) => CONFIG_ESCRITA.has(arg));
  return !temLeitura || temEscrita;
}

/** Subcomandos que escrevem ou só leem conforme o argumento. */
const GIT_DEPENDE_DO_ARGUMENTO = new Map([
  ["branch", (args) => !soListagem(args)],
  ["tag", (args) => !soListagem(args)],
  ["stash", stashEscreve],
  ["remote", (args) => acaoEscreve(args, "show", "get-url")],
  ["worktree", (args) => acaoEscreve(args, "list")],
  ["submodule", (args) => acaoEscreve(args, "status", "summary")],
  ["notes", (args) => acaoEscreve(args, "list", "show")],
  ["reflog", reflogEscreve],
  ["config", configEscreve],
]);

/** `git commit`, se os argumentos depois de `git` escrevem; senão null. */
function escritaDoGit(args) {
  let i = 0;
  while (i < args.length && args[i].startsWith("-")) {
    i += GIT_OPCOES_COM_VALOR.has(args[i]) ? 2 : 1;
  }
  const subcomando = args[i];
  if (subcomando === undefined) return null;
  const resto = args.slice(i + 1);
  const depende = GIT_DEPENDE_DO_ARGUMENTO.get(subcomando);
  const escreve = GIT_SEMPRE_ESCREVE.has(subcomando) || (depende !== undefined && depende(resto));
  return escreve ? `git ${subcomando}` : null;
}

/** Ações do gh que publicam, alteram ou apagam algo no GitHub, por grupo. */
const GH_ESCRITA = new Map([
  ["pr", new Set(["create", "merge", "close", "reopen", "edit", "comment", "review", "ready",
    "lock", "unlock", "checkout", "update-branch", "revert"])],
  ["issue", new Set(["create", "close", "reopen", "edit", "comment", "delete", "lock", "unlock",
    "transfer", "pin", "unpin", "develop"])],
  ["release", new Set(["create", "delete", "delete-asset", "edit", "upload"])],
  ["repo", new Set(["create", "delete", "edit", "fork", "rename", "archive", "unarchive", "sync",
    "set-default"])],
  ["label", new Set(["create", "delete", "edit", "clone"])],
  ["secret", new Set(["set", "delete", "remove"])],
  ["variable", new Set(["set", "delete", "remove"])],
  ["workflow", new Set(["run", "enable", "disable"])],
  ["run", new Set(["rerun", "cancel", "delete"])],
  ["gist", new Set(["create", "edit", "delete", "rename"])],
  ["cache", new Set(["delete"])],
]);

// O gh api usa GET por padrão, mas passa sozinho a POST quando recebe um campo (-f, -F, --input).
function apiEscreve(args) {
  let metodo;
  let temCampo = false;
  for (let i = 0; i < args.length; i++) {
    const arg = args[i];
    if (arg === "-X" || arg === "--method") metodo = args[++i];
    else if (arg.startsWith("--method=")) metodo = arg.slice("--method=".length);
    else if (arg.startsWith("-X")) metodo = arg.slice(2);
    else if (/^(?:-[fF]|--field|--raw-field|--input)/.test(arg)) temCampo = true;
  }
  if (metodo !== undefined) return !/^(?:GET|HEAD)$/i.test(metodo);
  return temCampo;
}

/** `gh pr create`, se os argumentos depois de `gh` escrevem; senão null. */
function escritaDoGh(args) {
  // `-R dono/repo` e `--repo dono/repo` levam o valor junto; o resto das flags fica de fora.
  const palavras = [];
  for (let i = 0; i < args.length; i++) {
    if (args[i] === "-R" || args[i] === "--repo") i++;
    else if (!args[i].startsWith("-")) palavras.push(args[i]);
  }
  const [grupo, acao] = palavras;
  if (grupo === "api") return apiEscreve(args) ? "gh api" : null;
  const acoes = GH_ESCRITA.get(grupo);
  return acoes !== undefined && acoes.has(acao) ? `gh ${grupo} ${acao}` : null;
}

// Separa o comando em trechos e cada trecho em palavras, sem as aspas. Fora de aspas, ; & | ( )
// crase e quebra de linha fecham o trecho: em `git status && git commit` cada comando é conferido
// sozinho, e a leitura do primeiro não libera a escrita do segundo. Dentro de aspas duplas só \" e
// \\ escapam, porque no PowerShell a barra invertida é separador de caminho.
function trechos(texto) {
  const resultado = [];
  let palavras = [];
  let palavra = "";
  let temPalavra = false;
  let aspas = "";
  const fecharPalavra = () => {
    if (temPalavra) palavras.push(palavra);
    palavra = "";
    temPalavra = false;
  };
  const fecharTrecho = () => {
    fecharPalavra();
    if (palavras.length > 0) resultado.push(palavras);
    palavras = [];
  };
  for (let i = 0; i < texto.length; i++) {
    const c = texto[i];
    if (aspas) {
      if (c === aspas) aspas = "";
      else if (aspas === '"' && c === "\\" && (texto[i + 1] === '"' || texto[i + 1] === "\\")) {
        palavra += texto[++i];
      } else palavra += c;
    } else if (c === '"' || c === "'") {
      aspas = c;
      temPalavra = true;
    } else if (c === "\n" || ";&|()`".includes(c)) {
      fecharTrecho();
    } else if (/\s/.test(c)) {
      fecharPalavra();
    } else {
      palavra += c;
      temPalavra = true;
    }
  }
  fecharTrecho();
  return resultado;
}

/** O programa sem caminho e sem `.exe`, em minúsculas: `C:\Git\cmd\git.exe` vira `git`. */
function programa(palavra) {
  return palavra.split(/[\\/]/).pop().toLowerCase().replace(/\.exe$/, "");
}

// Comando dentro de outro shell chega como texto entre aspas: `bash -c "git push"`,
// `powershell -Command "git push"`, `iex "git push"`. Cada argumento é lido como comando.
const SHELLS = new Set([
  "bash", "sh", "zsh", "dash", "cmd", "powershell", "pwsh", "iex", "invoke-expression",
]);

/** A primeira escrita no git ou no GitHub que o comando faria, ou null. */
function primeiraEscrita(texto) {
  for (const palavras of trechos(texto)) {
    for (let i = 0; i < palavras.length; i++) {
      const nome = programa(palavras[i]);
      const depois = palavras.slice(i + 1);
      let escrita = null;
      if (nome === "git") escrita = escritaDoGit(depois);
      else if (nome === "gh") escrita = escritaDoGh(depois);
      else if (SHELLS.has(nome)) {
        for (const argumento of depois) {
          escrita = primeiraEscrita(argumento);
          if (escrita) break;
        }
      }
      if (escrita) return escrita;
    }
  }
  return null;
}

if (hooksDesligados) allow();

const payload = await readPayload();
const escrita = primeiraEscrita(String(payload?.tool_input?.command ?? ""));
if (!escrita) allow();

block(
  `\`${escrita}\` recusado: o agente não escreve no git nem no GitHub.\n` +
  "Commit, push, add, checkout, restore, reset, stash e tudo o que mexe no índice, no histórico,\n" +
  "nos branches, na árvore de trabalho ou no remoto são do mantenedor, sem exceção.\n" +
  "Deixe as mudanças na árvore de trabalho e sugira a mensagem de commit. Leitura segue livre:\n" +
  "status, diff, log, show, blame, grep, branch -a, stash list, remote -v, config --get.\n" +
  "Não procure outra forma de obter o mesmo efeito; se a recusa estiver errada, avise o mantenedor."
);
