# Roteiro do DeskFlow

Registro de estado do projeto. Uma sessão nova deve conseguir continuar lendo só este arquivo, o
`CLAUDE.md` e o que a entrega indicar.

| Documento | Responde |
|---|---|
| [Requisitos](requisitos.md) | *O quê*: regras, rotas, telas e critérios |
| Roteiro (este) | *Em que ordem* e *em que ponto estamos* |
| [Decisões](decisoes.md) | *Por quê* |

Se divergirem, os requisitos mandam.

## Estado atual

**Em 18/12/2026:** a Entrega 1 está pronta. O domínio abre chamado com módulo e prazo pela prioridade, permite
assumi-lo, controla as mudanças de status, registra a resolução e a reabertura, diz se está atrasado e recebe
comentários. Também cria o usuário com perfil e e-mail normalizado. Tudo com testes unitários, que o GitHub
Actions roda a cada push. Ainda não há API, banco nem tela. Requisitos na versão 1.1 e dezessete decisões
confirmadas em [decisoes.md](decisoes.md). Nada bloqueia o próximo passo.

**Próximo passo:** quebrar a Entrega 2, API em memória, em passos que caibam num commit cada.

## Entregas

O conteúdo de cada uma está na seção 9 dos requisitos.

| Entrega | Status | Não faz parte |
|---|---|---|
| 1. Domínio | `PRONTO` em 18/12/2026 | Banco, HTTP, `Email` como objeto de valor, eventos |
| 2. API em memória | `PENDENTE` | Banco, login (usuário fixo provisório), painel |
| 3. Banco | `PENDENTE` | Dapper, login, `rowversion` |
| 4. Acesso | `PENDENTE` | Gestão de perfis, refresh token |
| 5. Domínio rico | `PENDENTE` | E-mail de verdade, outbox |
| 6. Front: acesso | `PENDENTE` | Telas de chamado |
| 7. Front: telas | `PENDENTE` | Gestão de perfis |
| 8. Dapper e documentação | `PENDENTE` | Dapper fora do painel |
| 9. Publicação | `PENDENTE` | Hospedagem na nuvem |
| 10. Bônus | `PENDENTE` | O que está na seção 8 dos requisitos |

Status possíveis: `PENDENTE`, `EM ANDAMENTO` e `PRONTO`.

## Entrega 1, passo a passo

Um commit por passo. Em cada um, o teste vem antes do código, e o passo só termina com `dotnet test` verde
e sem avisos.

| # | Passo | Status |
|---|---|---|
| 1.1 | Criar a solution | `PRONTO` |
| 1.2 | Prazo por prioridade | `PRONTO` |
| 1.3 | Abrir chamado | `PRONTO` |
| 1.4 | Módulo do chamado | `PRONTO` |
| 1.5 | Assumir | `PRONTO` |
| 1.6 | Fluxo de status | `PRONTO` |
| 1.7 | Resolver e reabrir | `PRONTO` |
| 1.8 | Atraso | `PRONTO` |
| 1.9 | Comentários | `PRONTO` |
| 1.10 | Usuário | `PRONTO` |
| 1.11 | CI do back | `PRONTO` |
| 1.12 | Fechar a entrega | `PRONTO` |

### 1.1 Criar a solution

- **Fazer:** solution `DeskFlow`, projeto `src/DeskFlow.Domain` (`classlib`), projeto
  `tests/DeskFlow.UnitTests` (`xunit`) e a referência do segundo para o primeiro. Um
  `Directory.Build.props` na raiz com .NET 10, nullable ligado e avisos como erro (RNF-22). Apagar a
  `Class1.cs` do modelo.
- **Pronto quando:** `dotnet build` sai sem avisos e o teste de exemplo passa.
- **Commit:** `build: cria a solution com o domínio e os testes unitários`

### 1.2 Prazo por prioridade

- **Fazer:** o enum `Prioridade`, com os valores começando em 1, e a tabela da RN-01 num lugar só.
- **Testar:** as quatro prioridades, num único teste parametrizado, e um valor que não existe no enum.
- **Pronto quando:** o teste de exemplo do modelo foi apagado e os seus passam.
- **Commit:** `feat(tickets): calcula o prazo pela prioridade`

### 1.3 Abrir chamado

- **Fazer:** `DomainException`, o enum `StatusTicket` e o `Ticket` com um método estático `Abrir`. O momento
  entra como parâmetro (RNF-03). Nenhum construtor nem setter público.
- **Testar:** nasce Aberto, sem responsável e com o prazo certo; título e descrição vazios ou só com espaços
  são recusados; os espaços das pontas são removidos.
- **Não faz parte:** o tamanho dos textos, que é conferido na entrada da API, na Entrega 2 (D11).
- **Pronto quando:** não existe forma de criar um chamado sem título, sem descrição ou sem prazo.
- **Commit:** `feat(tickets): abre chamado com prazo e validação`

### 1.4 Módulo do chamado

- **Fazer:** o enum `Modulo`, com os valores do RF-03 começando em 1, e o módulo como parâmetro obrigatório de
  `Ticket.Abrir` (D15).
- **Testar:** o chamado guarda o módulo, e um valor que não existe no enum é recusado, como já acontece com a
  prioridade.
- **Ajustar:** os testes que já chamam `Abrir`, com textos de exemplo do cenário.
- **Não faz parte:** o filtro por módulo, que chega com os outros filtros, na Entrega 3.
- **Pronto quando:** não existe forma de criar um chamado sem módulo.
- **Commit:** `feat(tickets): identifica o módulo do chamado`

### 1.5 Assumir

- **Fazer:** o método `Assumir` (RN-04), que recebe o Id do atendente.
- **Testar:** assumir um chamado Aberto define o responsável e muda para Em atendimento; assumir um que já está
  Em atendimento troca só o responsável.
- **Não faz parte:** conferir se quem assume é atendente. Isso é da Entrega 4.
- **Commit:** `feat(tickets): permite assumir um chamado`

### 1.6 Fluxo de status

- **Fazer:** o método `AlterarStatus`, com as mudanças permitidas da RN-03 numa tabela, e não numa sequência de
  `if`.
- **Testar:** as 25 combinações de status de origem e destino. Por este método, 7 são aceitas e 18 recusadas:
  de Aberto para Em atendimento só se chega assumindo.
- **Completar o passo anterior:** testar `Assumir` nos status Aguardando cliente, Resolvido e Fechado.
- **Pronto quando:** nenhum teste depende da ordem de execução, e a mensagem de erro explica o motivo.
- **Commit:** `feat(tickets): controla as mudanças de status`

### 1.7 Resolver e reabrir

- **Fazer:** a data da resolução (RN-05).
- **Testar:** resolver guarda a data; reabrir apaga a data e mantém o responsável e o prazo original; fechar um
  resolvido mantém a data.
- **Commit:** `feat(tickets): registra a resolução e a reabertura`

### 1.8 Atraso

- **Fazer:** a pergunta "está atrasado?" (RN-02), que recebe o momento como parâmetro.
- **Testar:** antes, no instante exato e depois do prazo; resolvido e fechado nunca estão atrasados; um chamado
  reaberto depois do prazo já volta atrasado.
- **Commit:** `feat(tickets): identifica chamado atrasado`

### 1.9 Comentários

- **Fazer:** a entidade `Comentario`, com construtor `internal`, e o método `Comentar` no `Ticket` (RN-06). A
  lista sai como somente leitura.
- **Testar:** comentário vazio ou só com espaços é recusado; chamado Fechado recusa; Resolvido aceita; autor,
  texto e data ficam guardados; os espaços das pontas são removidos (D16).
- **Não faz parte:** o tamanho máximo, também da Entrega 2 (D11).
- **Pronto quando:** o projeto de testes não consegue criar um `Comentario` sem passar pelo `Ticket`.
- **Commit:** `feat(tickets): adiciona comentários ao chamado`

### 1.10 Usuário

- **Fazer:** o enum `Perfil` e o `Usuario`, com um método estático `Criar`. Ele recebe o hash pronto, nunca a
  senha. O e-mail ainda é texto, sem espaços nas pontas e em minúsculas.
- **Testar:** nome e e-mail obrigatórios, o e-mail normalizado e o nome sem os espaços das pontas (D17).
- **Não faz parte:** validar o formato do e-mail. Isso chega com o objeto de valor, na Entrega 5.
- **Commit:** `feat(usuarios): cria o usuário com perfil`

### 1.11 CI do back

- **Antes:** o repositório precisa estar no GitHub, com os commits anteriores enviados.
- **Fazer:** `.github/workflows/ci.yml`, que a cada push compila e roda os testes com o .NET 10 (RNF-21, D12).
- **Testar:** num branch à parte, um teste quebrado de propósito deixa a execução vermelha.
- **Não faz parte:** o front, que entra no CI na Entrega 6, e o Docker, na Entrega 9.
- **Pronto quando:** o último commit aparece verde na aba Actions do GitHub.
- **Commit:** `build: compila e testa o back a cada push`

### 1.12 Fechar a entrega

- Conferir que o `Domain` não tem pacote nem referência (RNF-01) e que não há `DateTime.Now` (RNF-03).
- Marcar em `requisitos.md` o que foi atendido e pedir a revisão da entrega.
- Corrigir o que a revisão apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega do domínio`

## Como usar

1. **Uma entrega por vez**, na ordem.
2. Leia a linha dela nos requisitos e só os requisitos citados.
3. Quebre em passos que caibam num commit cada. O mantenedor escreve; o Claude explica e revisa.
4. **Não amplie o escopo.** "Não faz parte" vale tanto quanto o conteúdo.
5. **Faltou decisão? Pare**, pergunte e registre em [decisoes.md](decisoes.md).

## Como fechar uma entrega

1. `dotnet build` sem aviso e `dotnet test` verde, com o código de saída conferido.
2. Com front: `npm run type-check` e `npm run test:unit -- --run`.
3. Cada critério dos requisitos tem teste ou foi conferido à mão, e foi marcado em `requisitos.md`.
4. Regra de negócio nova tem teste que tenta violá-la.
5. Rota nova tem teste de quem **não** pode usá-la.
6. Decisão tomada no caminho está em `decisoes.md`, com o porquê.
7. O `README.md`, quando existir, continua verdadeiro.
8. Status `PRONTO` com a data aqui, e "Estado atual" reescrito, sem acumular parágrafo.
