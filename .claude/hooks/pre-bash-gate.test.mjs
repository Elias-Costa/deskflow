// node --test .claude/hooks/
import assert from "node:assert/strict";
import { spawnSync } from "node:child_process";
import { dirname, join } from "node:path";
import test from "node:test";
import { fileURLToPath } from "node:url";

const hook = join(dirname(fileURLToPath(import.meta.url)), "pre-bash-gate.mjs");

function executar(ferramenta, comando, desligado = "0") {
  return spawnSync(process.execPath, [hook], {
    input: JSON.stringify({ hook_event_name: "PreToolUse", tool_name: ferramenta, tool_input: { command: comando } }),
    encoding: "utf8",
    env: { ...process.env, DESKFLOW_SKIP_HOOKS: desligado },
  });
}

function recusa(comandos, ferramenta = "Bash") {
  for (const comando of comandos) assert.equal(executar(ferramenta, comando).status, 2, comando);
}

function libera(comandos, ferramenta = "Bash") {
  for (const comando of comandos) assert.equal(executar(ferramenta, comando).status, 0, comando);
}

test("recusa commit e push, inclusive nas formas que a regex antiga deixava passar", () => {
  recusa([
    "git commit -m x",
    "git -C . commit -m x",
    "git -c user.name=x commit -m x",
    "git --no-pager commit",
    "(git commit -m x)",
    "git -C . push origin main",
    "git push origin feat/x",
    "cd web && git push origin main",
    "npm test; git push",
    "/usr/bin/git push",
    "env GIT_AUTHOR_NAME=x git commit -m x",
    "echo $(git commit -m x)",
    'bash -c "git commit -m x"',
    "cmd /c git push",
  ]);
});

test("recusa o que apaga trabalho não commitado ou mexe em branch, tag e config", () => {
  recusa([
    "git add .",
    "git stage README.md",
    "git checkout -- README.md",
    "git restore README.md",
    "git reset --hard",
    "git stash",
    "git stash pop",
    "git clean -fd",
    "git switch main",
    "git pull",
    "git rm --cached x",
    "git branch -D feat/x",
    "git branch feat/x",
    "git tag v1",
    "git tag -a v1 -m x",
    "git config user.name x",
    "git config --unset user.name",
    "git remote add origem x",
    "git worktree add ../x",
    "git reflog expire --all",
  ]);
});

test("recusa escrita no GitHub, inclusive o gh api que vira POST sozinho", () => {
  recusa([
    "gh pr create --title x",
    "gh -R dono/repo pr merge 3",
    "gh issue comment 3 -b x",
    "gh pr checkout 3",
    "gh api repos/dono/repo/issues -f title=x",
    "gh api -X DELETE repos/dono/repo",
    "gh api --method=PATCH repos/dono/repo",
    "gh release create v1",
  ]);
});

test("vale também para o PowerShell", () => {
  recusa([
    "git commit -m 'x'",
    "cd x; git push",
    '& "C:\\Program Files\\Git\\cmd\\git.exe" commit -m x',
    'Invoke-Expression "git push"',
    "git add -A; if ($?) { git commit -m 'x' }",
    "git commit -m @'\nmensagem\n'@",
  ], "PowerShell");
  libera(["git status --short", "git log --oneline -5"], "PowerShell");
});

test("deixa passar leitura", () => {
  libera([
    "git status --short",
    "git diff HEAD~1",
    "git log --oneline | head",
    "git show HEAD:README.md",
    "git -C . status",
    "git branch",
    "git branch -a",
    "git branch --show-current",
    "git tag",
    "git tag -l",
    "git stash list",
    "git stash show -p",
    "git remote -v",
    "git remote get-url origin",
    "git config --get core.autocrlf",
    "git config --list",
    "git config get user.name",
    "git merge-base HEAD main",
    "git reflog",
    "git worktree list",
    "git fetch",
    "git ls-files --eol",
    "git rev-parse --abbrev-ref HEAD",
    "gh pr view 3",
    "gh pr list --limit 5",
    "gh issue view 3",
    "gh api repos/dono/repo/pulls",
    "gh api -X GET repos/dono/repo/issues -f state=open",
    'rg -n "git commit" docs',
    "echo '{\"tool_input\":{\"command\":\"git push origin main\"}}' | node pre-bash-gate.mjs",
    "dotnet test",
    "",
  ]);
});

test("payload ilegível não é prova de escrita", () => {
  const resultado = spawnSync(process.execPath, [hook], {
    input: "isto não é json",
    encoding: "utf8",
    env: { ...process.env, DESKFLOW_SKIP_HOOKS: "0" },
  });
  assert.equal(resultado.status, 0);
});

test("a válvula de escape desliga o hook inteiro, e só vale no ambiente do Claude Code", () => {
  assert.equal(executar("Bash", "git commit -m x", "1").status, 0);
  // Como prefixo do comando ela não chega ao hook: o comando é só texto no payload.
  assert.equal(executar("Bash", "DESKFLOW_SKIP_HOOKS=1 git commit -m x").status, 2);
});
