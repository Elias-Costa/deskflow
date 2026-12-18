// Utilitários compartilhados pelos hooks do DeskFlow.
import { spawnSync } from "node:child_process";
import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";

/** Raiz do repositório: dois níveis acima de .claude/hooks/. */
export const projectDir = resolve(dirname(fileURLToPath(import.meta.url)), "..", "..");

/** Lê o payload JSON que o Claude Code entrega na stdin do hook. */
export async function readPayload() {
  const chunks = [];
  for await (const chunk of process.stdin) chunks.push(chunk);
  try {
    return JSON.parse(Buffer.concat(chunks).toString("utf8") || "{}");
  } catch {
    return {};
  }
}

/** Bloqueia a ferramenta: exit 2 faz o Claude Code cancelar a chamada e ler o stderr. */
export function block(motivo) {
  process.stderr.write(`\n[hook deskflow] BLOQUEADO\n${motivo}\n`);
  process.exit(2);
}

/** Deixa passar, opcionalmente com um aviso que não interrompe nada. */
export function allow(aviso) {
  if (aviso) process.stderr.write(`[hook deskflow] aviso: ${aviso}\n`);
  process.exit(0);
}

/**
 * Válvula de escape explícita, para quando o guardrail estiver errado. É lida do ambiente em que
 * o Claude Code foi aberto e vale para a sessão inteira: como prefixo de um comando ela não chega
 * aqui, porque o comando é só texto no payload.
 */
export const hooksDesligados = process.env.DESKFLOW_SKIP_HOOKS === "1";

export function git(args) {
  return spawnSync("git", ["-C", projectDir, ...args], { encoding: "utf8" });
}

export function temCommits() {
  return git(["rev-parse", "--verify", "HEAD"]).status === 0;
}
