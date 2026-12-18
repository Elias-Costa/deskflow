# Hooks do DeskFlow

Regra escrita é pedido; hook é barreira. Estes cobrem o que custa mais caro esquecer. São do evento
`PreToolUse`, configurados em `.claude/settings.json`. Código de saída 0 deixa passar; 2 cancela a chamada
e devolve o motivo ao Claude.

Os dois usam `onFailure: "block"`: se o script sumir, quebrar ou estourar o tempo, a chamada também é
cancelada. Sem isso, um hook quebrado deixaria tudo passar em silêncio. O custo aceito é que, sem o Node
instalado, o agente não roda comando nem edita arquivo. Exige o Claude Code 2.1.295 ou mais novo.

## `pre-bash-gate.mjs` (Bash e PowerShell)

O agente não escreve no git nem no GitHub: commit, push, add, checkout, restore, reset, stash, branch,
tag, `gh pr create` e afins. Um checkout ou reset apagaria o que ainda não foi commitado. Leitura passa.

O comando é lido palavra por palavra, então `git status && git commit`, `git -C . push` e
`bash -c "git push"` também são barrados. O custo aceito é o falso positivo: `echo git commit` é recusado.

As regras `deny` do `settings.json` são a segunda camada e valem mesmo com o hook desligado.

## `pre-write-guard.mjs` (Write e Edit)

| Situação | Ação |
|---|---|
| Migration do EF Core que já está no HEAD | bloqueia |
| `AppDbContextModelSnapshot.cs` ou migration nova | passa |
| Chave AWS, chave PEM, token do GitHub, credencial em URL ou em connection string | bloqueia |
| `Chave` do JWT com valor em `appsettings*.json` | bloqueia |
| Senha, secret ou token com valor literal de 8 ou mais caracteres | bloqueia |
| O mesmo com `${VAR}`, `sua-senha-aqui` ou frase com espaço | passa |
| Senha literal em `tests/`, `.spec.ts`, `.http` e `.md` | passa |

Limite conhecido: segredo com espaço no meio não é visto. É guarda parcial, não substitui a atenção.

## Testar

```bash
node --test .claude/hooks/*.test.mjs
```

Ao mexer num padrão, acrescente o caso ao teste.

## Válvula de escape

Abra o Claude Code com `DESKFLOW_SKIP_HOOKS=1` no ambiente. Vale para a sessão inteira; como prefixo de
um comando, não tem efeito. Uso frequente pelo mesmo motivo é sinal de padrão mal calibrado: ajuste o hook.

## Hook novo

Se precisa acontecer **sempre, sem perguntar**, é hook. Se é convenção, é `CLAUDE.md` ou `.claude/rules/`.
