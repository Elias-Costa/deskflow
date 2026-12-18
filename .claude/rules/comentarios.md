---
description: Como escrever comentário, texto de tela e README num repositório público.
paths: ["src/**", "tests/**", "web/**", "README.md"]
---

# Comentários e textos

**O repositório é público.** O comentário precisa se explicar sozinho, sem mandar o leitor a outro
arquivo.

1. **Português com acentuação correta**, sem travessão. Use vírgula, dois-pontos ou parênteses.
2. **Comentário explica o porquê, nunca o quê.** O que o código faz, o código já diz.
3. **Descreva o estado atual, não a história.** Nada de "antes era string" ou "mudado na entrega 5".
4. **ID de requisito pode** (`RN-03`, `RNF-06`).
5. **Não pode:** sigla de decisão (`D10`), número de entrega ou caminho de `docs/` e `.claude/`.
   Escreva o motivo no lugar.
6. **Mensagem de erro da API é texto de tela:** frase em português, com maiúscula e ponto final, sem
   nome de classe nem valor de enum.
7. **Nome em teste é neutro** e descreve o comportamento: `Nao_permite_comentar_chamado_fechado`.

## Conferir antes de fechar

```bash
rg -n "—|–" src tests web/src README.md
rg -n "\bD[0-9]+\b|[Ee]ntrega [0-9]|\.claude/|docs/" src tests web/src
```

Os dois devem sair vazios.
