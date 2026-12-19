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

**Em 19/12/2026:** a Entrega 1 está pronta. O domínio abre chamado com módulo e prazo pela prioridade, permite
assumi-lo, controla as mudanças de status, registra a resolução e a reabertura, diz se está atrasado e recebe
comentários. Também cria o usuário com perfil e e-mail normalizado. Tudo com testes unitários, que o GitHub
Actions roda a cada push. Da Entrega 2, dividida em onze passos, os dez primeiros estão prontos: a API sobe,
devolve os erros em `ProblemDetails`, lê e escreve os enums do chamado pelo nome, abre chamado em
`POST /api/tickets`, guardado em memória e em nome de um usuário fixo, mostra o detalhe em `GET /api/tickets/{id}`,
lista em `GET /api/tickets`, por prioridade, prazo e número, com paginação, muda o status em
`PATCH /api/tickets/{id}/status`, assume em `POST /api/tickets/{id}/assumir` e comenta em
`POST /api/tickets/{id}/comentarios`, tudo com testes que fazem a requisição. As rotas validam o que recebem e devolvem
400 com a lista de erros por campo, em português. O `GlobalExceptionHandler` responde 404 ao chamado inexistente, 422 à
regra de negócio violada, com a mensagem do domínio, e 500 ao erro inesperado, que vai para o log. Em desenvolvimento, a
documentação fica em `/scalar/v1`. Ainda não há banco nem tela. Requisitos na versão 1.1 e vinte e sete decisões
confirmadas em [decisoes.md](decisoes.md). Nada bloqueia o próximo passo.

**Próximo passo:** o 2.11, fechar a entrega.

## Entregas

O conteúdo de cada uma está na seção 9 dos requisitos.

| Entrega | Status | Não faz parte |
|---|---|---|
| 1. Domínio | `PRONTO` em 18/12/2026 | Banco, HTTP, `Email` como objeto de valor, eventos |
| 2. API em memória | `EM ANDAMENTO` | Banco, login (usuário fixo provisório), painel |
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

## Entrega 2, passo a passo

Um commit por passo. Em cada um, o teste vem antes do código e faz a requisição de verdade (D21), e o passo só
termina com `dotnet test` verde e sem avisos. Nenhuma rota confere perfil nem visibilidade: 401, 403 e a RN-07 são
da Entrega 4 (D20).

| # | Passo | Status |
|---|---|---|
| 2.1 | Criar os projetos da API | `PRONTO` |
| 2.2 | Enums pelo nome | `PRONTO` |
| 2.3 | Abrir chamado | `PRONTO` |
| 2.4 | Documentação no Scalar | `PRONTO` |
| 2.5 | Ver o detalhe | `PRONTO` |
| 2.6 | Validar a entrada | `PRONTO` |
| 2.7 | Listar | `PRONTO` |
| 2.8 | Mudar o status | `PRONTO` |
| 2.9 | Assumir | `PRONTO` |
| 2.10 | Comentar | `PRONTO` |
| 2.11 | Fechar a entrega | `PENDENTE` |

### 2.1 Criar os projetos da API

- **Fazer:** `src/DeskFlow.Application` (`classlib`), que referencia o `Domain`; `src/DeskFlow.Api` (`webapi` com
  controllers), que referencia a `Application` e responde em `http://localhost:5280`, sem HTTPS; e
  `tests/DeskFlow.IntegrationTests` (`xunit`), que referencia a `Api` e usa o pacote
  `Microsoft.AspNetCore.Mvc.Testing` na versão 10, porque a mais nova exige o .NET 11. Todo erro sai em
  `ProblemDetails` (seção 4). Apagar os exemplos dos modelos.
- **Testar:** uma rota que não existe devolve 404 em `ProblemDetails`.
- **Não faz parte:** a `Infrastructure`, que nasce com o banco, na Entrega 3, e a autenticação, na Entrega 4.
- **Pronto quando:** a API sobe na porta 5280, e o `dotnet test` da raiz roda os dois projetos de teste.
- **Commit:** `build: cria os projetos da API e dos testes de integração`

### 2.2 Enums pelo nome

- **Fazer:** na `Api`, o conversor de JSON que lê e escreve `Prioridade`, `Modulo` e `StatusTicket` pelo nome
  (seção 4, D26), já registrado nos controllers.
- **Testar:** direto no conversor, porque ainda não há rota. O nome exato é aceito, e o valor é escrito pelo nome.
  São recusados: nome desconhecido, `alta` em minúsculas, `"Baixa, Media"`, o número `2` e o texto `"2"`.
- **Commit:** `feat(tickets): lê e escreve os enums pelo nome`

### 2.3 Abrir chamado

- **Fazer:** o `POST /api/tickets` (RF-03), do controller ao domínio: a classe que guarda os chamados em memória e
  gera o número (D18, D19), o `IUsuarioAtual` com o usuário fixo (D20), o `TicketService` (D25), que recebe o
  `TimeProvider` (RNF-03), e os DTOs de entrada e de saída. A saída tem os nomes do domínio em `camelCase`, mais
  `id` e `atrasado`, e as pessoas como objeto (D23).
- **Testar:** devolve 201 com o chamado Aberto, sem responsável, com o usuário fixo como solicitante e o prazo
  contado do relógio de teste; um `solicitanteId` enviado no corpo é ignorado; o primeiro chamado é o 1 e o segundo,
  o 2; vários abertos ao mesmo tempo nunca recebem o mesmo número.
- **Não faz parte:** o `Location`, que precisa da rota do passo 2.5, e os limites de tamanho, do 2.6.
- **Pronto quando:** cada teste sobe a própria API, sem chamados de outro teste, e nenhum depende do relógio da
  máquina.
- **Commit:** `feat(tickets): abre chamado pela API`

### 2.4 Documentação no Scalar

- **Fazer:** a descrição da API em OpenAPI e a página do Scalar, só em desenvolvimento, e um arquivo `.http` com a
  requisição de abrir chamado. Os próximos passos acrescentam as suas nesse arquivo.
- **Testar:** `/scalar/v1` responde 200 em desenvolvimento e 404 em produção; a descrição não mostra nenhum enum
  como número. O OpenAPI tem opções de JSON separadas das dos controllers, e o conversor do 2.2 precisa estar nas
  duas.
- **Pronto quando:** dá para abrir um chamado em `http://localhost:5280/scalar/v1`.
- **Commit:** `feat: mostra a documentação da API no Scalar`

### 2.5 Ver o detalhe

- **Fazer:** o `GET /api/tickets/{id}` (RF-05), a `NaoEncontradoException`, na `Application`, e o
  `GlobalExceptionHandler`, na `Api`, único lugar que traduz exceção em HTTP. O 201 do passo 2.3 ganha o `Location`.
- **Testar:** o detalhe traz todos os dados, com `resolvidoEm` nulo e `comentarios` vazio; `atrasado` muda quando o
  relógio de teste passa do prazo; o `Location` de quem abriu leva ao chamado; número inexistente devolve 404; um
  erro inesperado, como um relógio de teste que lança exceção, devolve 500 sem a mensagem da exceção.
- **Pronto quando:** o controller não tem `try/catch`, e o erro inesperado aparece no log. No .NET 10, a exceção que
  o tratador assume não vai sozinha para o log.
- **Commit:** `feat(tickets): mostra o detalhe do chamado`

### 2.6 Validar a entrada

- **Fazer:** os limites do RF-03 no DTO de abertura (D11), contados sem os espaços das pontas (D24), com mensagens
  em português.
- **Testar:** título com 4, 5, 120 e 121 caracteres; descrição com 4000 e 4001; `"  ab  "` como título; descrição só
  com espaços, que o `[Required]` implícito do ASP.NET Core deixa passar; cada campo ausente; prioridade e módulo
  desconhecidos. Todo valor inválido devolve 400, e título e descrição errados aparecem na mesma resposta. O enum
  desconhecido falha antes, na leitura do JSON: a chave dele é `$.prioridade`, e os erros dos outros campos não vêm
  junto.
- **Pronto quando:** a lista de erros diz `titulo`, e não `Titulo`, e nenhuma resposta mostra nome de classe. Por
  padrão, o ASP.NET Core faz o contrário nos dois casos.
- **Commit:** `feat(tickets): valida os dados do chamado na entrada`

### 2.7 Listar

- **Fazer:** o `GET /api/tickets` com a ordem do RF-04 e a resposta paginada da seção 4 (D22). Cada item traz `id`,
  `titulo`, `status`, `prioridade`, `solicitante`, `responsavel`, `prazo` e `atrasado`.
- **Testar:** a ordem por prioridade, depois prazo, depois número; sem parâmetros, página 1 com 20 itens; nenhum
  item repetido nem sumido entre as páginas; a última página incompleta; lista vazia, com `total` e `totalPaginas`
  em zero; página 0, tamanho 0 e tamanho 101 devolvem 400.
- **Não faz parte:** filtros e busca, que chegam com o banco, na Entrega 3.
- **Commit:** `feat(tickets): lista os chamados com paginação`

### 2.8 Mudar o status

- **Fazer:** o `PATCH /api/tickets/{id}/status` (RF-07), com `status` no corpo, e a `DomainException` como 422 no
  `GlobalExceptionHandler`.
- **Testar:** fechar um chamado Aberto devolve 204, e o detalhe mostra Fechado; uma mudança proibida devolve 422 com
  a mensagem do domínio e não muda o chamado; número inexistente devolve 404; status ausente ou desconhecido, 400.
- **Não faz parte:** repetir aqui as 25 combinações, que os testes do domínio já cobrem.
- **Commit:** `feat(tickets): muda o status pela API`

### 2.9 Assumir

- **Fazer:** o `POST /api/tickets/{id}/assumir` (RF-06), sem corpo. O responsável é o usuário atual.
- **Testar:** assumir devolve 204, e o detalhe mostra Em atendimento com o responsável; chamado Fechado devolve 422;
  número inexistente, 404. Com todas as mudanças possíveis, testar o fluxo inteiro: abrir, assumir, resolver e
  reabrir, com `resolvidoEm` preenchido e depois nulo (RN-05).
- **Commit:** `feat(tickets): assume um chamado pela API`

### 2.10 Comentar

- **Fazer:** o `POST /api/tickets/{id}/comentarios` (RF-08), com `texto` no corpo. O autor é o usuário atual. O 201
  traz o comentário e não tem `Location`, porque nenhuma rota busca um comentário só.
- **Testar:** devolve autor, texto e data; o detalhe mostra os comentários do mais antigo para o mais novo; texto
  ausente, só com espaços ou com 2001 caracteres devolve 400, e com 2000 é aceito; chamado Fechado devolve 422, e
  Resolvido aceita; número inexistente, 404.
- **Commit:** `feat(tickets): comenta no chamado pela API`

### 2.11 Fechar a entrega

- Conferir que o `Domain` não tem pacote nem referência, que a `Application` só referencia o `Domain` (RNF-01), que
  nenhum controller tem regra (RNF-02) e que não há `DateTime.Now` (RNF-03).
- Percorrer o fluxo pelo Scalar: abrir, assumir, comentar, resolver e fechar.
- Marcar em `requisitos.md` só o critério atendido por inteiro. O que depende de tela, login ou banco continua
  aberto.
- Pedir a revisão da entrega. O teste de quem **não** pode usar a rota fica para a Entrega 4, com o login.
- Corrigir o que a revisão apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega da API em memória`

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
