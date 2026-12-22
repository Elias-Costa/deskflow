# DeskFlow: documento de requisitos

| | |
|---|---|
| **Versão** | 1.7, de 22/12/2026 |
| **Produto** | Sistema de chamados (help desk) com prazo de atendimento por prioridade |
| **Stack** | .NET 10, SQL Server, EF Core, Dapper e Vue 3 |

## 1. Visão geral

Quando pedidos de suporte chegam por e-mail e conversa, ninguém sabe quem está cuidando de quê nem o que está atrasado. O DeskFlow reúne os pedidos em **chamados**. O cliente abre e acompanha os seus; a equipe assume, resolve e enxerga o que passou do prazo.

**Cenário:** o suporte de uma empresa que vende um sistema de gestão para o agronegócio. Quem abre os chamados são os usuários desse sistema, em revendas de insumos, cooperativas e fazendas.

**Objetivos:**

- todo chamado tem um status claro e, depois de assumido, um responsável;
- o prazo é calculado pela prioridade, e o atraso fica visível para todos;
- cada pessoa vê e faz só o que o seu perfil permite.

### 1.1 Perfis

| Perfil | O que pode fazer |
|---|---|
| **Cliente** | Abrir chamados, ver os próprios e comentar neles |
| **Agente** | Tudo o que o cliente faz, em todos os chamados, além de assumir, mudar status e ver o painel |
| **Admin** | Tudo o que o agente faz, além de alterar o perfil dos usuários (RF-11) |

**Atendente** é quem tem perfil Agente ou Admin.

### 1.2 Vocabulário

Estes termos são usados também no código, em classes, métodos e telas.

| Termo | Significado |
|---|---|
| Chamado (`Ticket`) | Um pedido de suporte |
| Solicitante | Quem abriu o chamado |
| Responsável | O atendente que assumiu o chamado |
| Módulo | A área do sistema de gestão a que o chamado se refere |
| SLA | O prazo para resolver, definido pela prioridade |
| Atrasado | Passou do prazo sem ser resolvido nem fechado |
| Assumir | Tornar-se responsável pelo chamado |
| Reabrir | Voltar um chamado resolvido para atendimento |

### 1.3 Prioridade dos requisitos

| Nível | Significado |
|---|---|
| **Essencial** | Sem isto o sistema não cumpre o objetivo. Forma a primeira versão utilizável. |
| **Importante** | Completa o produto. Pode ficar para depois do essencial. |
| **Bônus** | Só depois de todo o resto estar pronto e testado. |

## 2. Regras de negócio

### RN-01: prazo (SLA)

O prazo é definido na abertura e não muda depois. São horas corridas, sem descontar noites nem fins de semana.

| Prioridade | Prazo |
|---|---|
| Crítica | 4 horas |
| Alta | 8 horas |
| Média | 24 horas |
| Baixa | 72 horas |

### RN-02: atraso

- Um chamado está atrasado quando o momento atual é **posterior** ao prazo e o status não é Resolvido nem Fechado.
- No instante exato do prazo, ainda não está atrasado.
- Um chamado resolvido deixa de contar como atrasado, mesmo que tenha sido resolvido fora do prazo.

### RN-03: fluxo de status

Todo chamado começa **Aberto**. Só estas oito mudanças são permitidas:

| De | Para |
|---|---|
| Aberto | Em atendimento (só ao assumir, RN-04) ou Fechado |
| Em atendimento | Aguardando cliente ou Resolvido |
| Aguardando cliente | Em atendimento ou Resolvido |
| Resolvido | Fechado ou Em atendimento (reabertura, RN-05) |
| Fechado | Nenhum: é o estado final |

- Qualquer outra mudança é recusada, inclusive "mudar" para o mesmo status.
- Nenhum chamado fica Em atendimento sem responsável.

### RN-04: assumir

- Só um atendente pode assumir.
- Assumir um chamado Aberto o coloca Em atendimento.
- Assumir um chamado Em atendimento ou Aguardando cliente troca o responsável e mantém o status.
- Não é possível assumir um chamado Resolvido ou Fechado.

### RN-05: resolução e reabertura

- Ao resolver, o sistema guarda a data da resolução.
- Ao reabrir, a data da resolução é apagada, e o responsável e o prazo original são mantidos. Um chamado reaberto pode, portanto, já voltar atrasado.

### RN-06: comentários

- O solicitante e qualquer atendente podem comentar.
- O comentário não pode ser vazio nem ter só espaços.
- Chamado Fechado não recebe comentários. Resolvido ainda recebe.
- Comentários não são editados nem apagados.

### RN-07: visibilidade

- O cliente só enxerga os chamados que abriu. O atendente enxerga todos.
- Pedir o chamado de outra pessoa devolve **404**, a mesma resposta de um chamado que não existe. Assim o sistema não revela que ele existe.

### RN-08: e-mail do usuário

- O e-mail é salvo sem espaços nas pontas e em minúsculas, com até 200 caracteres.
- Ele precisa ser só o endereço: `ana@empresa.com` vale; `Ana <ana@empresa.com>` não.
- Não pode haver dois usuários com o mesmo e-mail, mesmo em cadastros simultâneos.

### RN-09: perfis

- Quem se cadastra sozinho é sempre Cliente.
- Só um Admin altera perfis, e não pode alterar o próprio. Ao alterar, a API confere no banco se quem pede ainda é Admin, porque o token de quem foi rebaixado continua válido até vencer. Assim o sistema não fica sem Admin.

## 3. Requisitos funcionais

### RF-01: cadastrar-se · Importante

Uma pessoa cria a própria conta com nome, e-mail e senha.

- [x] Nome: obrigatório, até 100 caracteres. Senha: de 8 a 100 caracteres. E-mail: RN-08.
- [x] Cadastro válido devolve o token, o Id, o nome e o perfil, e a pessoa já entra no sistema.
- [x] E-mail já usado devolve 409.
- [ ] A tela mostra o tamanho aceito da senha antes do erro.

### RF-02: entrar e sair · Essencial

- [x] E-mail e senha corretos devolvem o token, o Id, o nome e o perfil.
- [x] E-mail inexistente e senha errada devolvem **a mesma** resposta 401.
- [x] Sem login, qualquer tela leva ao login e, depois de entrar, volta à tela pedida.
- [x] Se o token expirar durante o uso, a pessoa volta ao login.
- [x] Sair apaga a sessão do navegador.

### RF-03: abrir chamado · Essencial

- [x] Título: de 5 a 120 caracteres. Descrição: até 4000. Prioridade: Baixa, Média, Alta ou Crítica. Módulo: Vendas, Estoque, Fiscal, Financeiro, Receituário agronômico ou Outro. Todos são obrigatórios.
- [x] O solicitante é sempre quem está logado, e nunca vem no corpo da requisição.
- [x] Sucesso devolve 201, com o cabeçalho `Location` e o chamado criado.
- [x] Erros de validação aparecem ao lado do campo correspondente.
- [x] Depois de abrir, a pessoa vai para o detalhe do chamado.
- [ ] A tela mostra o tamanho aceito do título antes do erro.

### RF-04: listar, filtrar e buscar · Essencial

- [x] A lista respeita a visibilidade (RN-07).
- [x] Filtros por status, prioridade, módulo e "somente atrasados", que podem ser combinados.
- [x] A busca procura o texto no título e na descrição, sem diferenciar maiúsculas.
- [x] Ordem: maior prioridade, depois prazo mais próximo, depois menor número. O último critério evita item repetido ou sumido entre páginas.
- [x] Paginação feita no banco, de 1 a 100 itens por página (padrão 20), com o total de itens e de páginas.
- [x] Mudar um filtro volta para a página 1.
- [x] Cada linha mostra número, título, status, prioridade, responsável e prazo. O atendente vê também o solicitante.
- [x] Chamado atrasado é destacado com cor **e** texto.
- [ ] Um botão limpa a busca e os filtros de uma vez, quando há algum ativo.

### RF-05: ver o detalhe · Essencial

- [x] Mostra todos os dados do chamado, inclusive a data de abertura e a da resolução, e os comentários do mais antigo para o mais novo, com autor e data.
- [x] Chamado inexistente ou de outra pessoa devolve 404, e a tela explica que ele não foi encontrado.
- [ ] Um link volta à lista com os filtros e a página de antes.

### RF-06: assumir · Essencial

- [x] Segue a RN-04. Sucesso devolve 204; um cliente recebe 403.

### RF-07: mudar o status · Essencial

- [x] Segue as RN-03 e RN-05. Sucesso devolve 204; mudança proibida devolve 422 com uma mensagem que explica o motivo; um cliente recebe 403.
- [x] A tela mostra ao atendente só as ações possíveis no status atual:

| Status | Ações na tela |
|---|---|
| Aberto | Assumir, Fechar |
| Em atendimento | Assumir para mim (se for de outra pessoa), Aguardar cliente, Resolver |
| Aguardando cliente | Assumir para mim (se for de outra pessoa), Retomar atendimento, Resolver |
| Resolvido | Reabrir, Fechar |
| Fechado | Nenhuma |

- [x] A API valida do mesmo jeito: esconder o botão não substitui a regra.
- [ ] Fechar pede confirmação na tela, porque não tem volta (RN-03).

### RF-08: comentar · Importante

- [x] Segue a RN-06, com até 2000 caracteres. Sucesso devolve 201 com o comentário.
- [x] O comentário aparece na tela sem recarregar a página.
- [x] Em chamado fechado, o campo de comentário não é exibido.

### RF-09: painel · Importante

- [x] Só atendentes acessam: um cliente recebe 403 na API e não vê o item no menu.
- [x] Mostra a quantidade de chamados em **cada um** dos cinco status, com zero quando não houver, e o total de atrasados.
- [x] Os números saem de uma consulta agregada no banco (RNF-06).
- [ ] Na tela, cada número abre a lista de chamados com o filtro correspondente.

### RF-10: avisar sobre a resolução · Bônus

- [x] Resolver um chamado dispara o evento de domínio `TicketResolvido`.
- [x] Nesta versão, o tratador só registra no log o convite para a pesquisa de satisfação. Não há envio de e-mail.
- [x] O evento só é tratado depois que a resolução foi salva.
- [x] Se o tratador falhar, o chamado continua resolvido, a API responde normalmente e a falha vai para o log.

### RF-11: gerenciar perfis · Bônus

- [ ] Um Admin lista os usuários (nome, e-mail e perfil) e altera o perfil de outra pessoa, seguindo a RN-09.
- [ ] Quem não é Admin recebe 403, inclusive o Admin rebaixado que tenta alterar um perfil com o token antigo. Alterar o próprio perfil devolve 422.
- [ ] O novo perfil vale a partir do próximo login, porque ele vai dentro do token.

## 4. Contrato da API

| Método | Rota | Acesso | Sucesso | Requisito |
|---|---|---|---|---|
| POST | `/api/auth/registrar` | Público | 200 | RF-01 |
| POST | `/api/auth/login` | Público | 200 | RF-02 |
| GET | `/api/tickets` | Autenticado | 200 | RF-04 |
| GET | `/api/tickets/{id}` | Autenticado | 200 | RF-05 |
| POST | `/api/tickets` | Autenticado | 201 | RF-03 |
| POST | `/api/tickets/{id}/assumir` | Atendente | 204 | RF-06 |
| PATCH | `/api/tickets/{id}/status` | Atendente | 204 | RF-07 |
| POST | `/api/tickets/{id}/comentarios` | Autenticado | 201 | RF-08 |
| GET | `/api/painel` | Atendente | 200 | RF-09 |
| GET | `/api/usuarios` | Admin | 200 | RF-11 |
| PATCH | `/api/usuarios/{id}/perfil` | Admin | 204 | RF-11 |
| GET | `/health` | Público | 200 | RNF-19 |

**Parâmetros da lista:** `status`, `prioridade`, `modulo`, `busca`, `somenteAtrasados`, `pagina` e `tamanhoPagina`. Em `status`, `prioridade` e `modulo`, vale um valor por parâmetro, pelo nome exato. Número, nome desconhecido, lista com vírgula e parâmetro repetido são recusados com 400. `busca` tem até 120 caracteres, e acima disso também é 400.

**Resposta da lista:** `itens`, `total`, `pagina`, `tamanhoPagina` e `totalPaginas`.

**Resposta do painel:** `porStatus`, uma lista com os cinco status na ordem da tabela da RN-03, cada um com `status` e `quantidade`, e `atrasados`, com o total de chamados atrasados.

**Formatos:**

- Propriedades em `camelCase`.
- Enums como texto: `Aberto`, `EmAtendimento`, `AguardandoCliente`, `Resolvido`, `Fechado`; `Baixa`, `Media`, `Alta`, `Critica`; `Vendas`, `Estoque`, `Fiscal`, `Financeiro`, `ReceituarioAgronomico`, `Outro`; `Cliente`, `Agente`, `Admin`. Valor ausente, desconhecido ou numérico no corpo é recusado com 400.
- Datas em UTC, no formato ISO 8601. A conversão para o horário local é da tela.

**Erros:** todos usam `ProblemDetails` (RFC 9457), inclusive 401 e 403.

| Código | Quando |
|---|---|
| 400 | Dados inválidos, com a lista de erros por campo |
| 401 | Sem token, token inválido ou login incorreto |
| 403 | Autenticado, mas sem permissão |
| 404 | Não existe ou não é visível para o usuário |
| 409 | E-mail já cadastrado, ou chamado alterado por outra pessoa ao mesmo tempo |
| 413 | Corpo da requisição maior que o limite do servidor |
| 422 | Regra de negócio violada |
| 500 | Erro inesperado: vai para o log, sem detalhes técnicos na resposta |

## 5. Modelo de domínio

```mermaid
erDiagram
    USUARIO ||--o{ TICKET : "abre"
    USUARIO |o--o{ TICKET : "é responsável por"
    TICKET ||--o{ COMENTARIO : "contém"
    USUARIO ||--o{ COMENTARIO : "escreve"
```

| Elemento | Tipo | Observações |
|---|---|---|
| `Ticket` | Entidade, raiz do agregado | Guarda as RN-01 a RN-06. Referencia usuários só pelo Id. |
| `Comentario` | Entidade dentro do agregado | Só nasce por `ticket.Comentar(...)`. A lista é somente leitura para quem está fora. |
| `Usuario` | Entidade, raiz do agregado | Nome, e-mail, hash da senha e perfil |
| `Email` | Objeto de valor | Um `record` imutável que se valida ao ser criado (RN-08) |
| `TicketResolvido` | Evento de domínio | Id do chamado e momento da resolução (RF-10) |

## 6. Requisitos não funcionais

### 6.1 Arquitetura

| ID | Requisito | Prioridade |
|---|---|---|
| RNF-01 | Quatro projetos: `Domain`, `Application`, `Infrastructure` e `Api`. O `Domain` não referencia nenhum outro projeto nem pacote. A `Application` define interfaces, e a `Infrastructure` as implementa. | Essencial |
| RNF-02 | Regra de negócio fica no domínio. Controllers só traduzem HTTP, e não existe forma de mudar o status sem passar pelo `Ticket`. | Essencial |
| RNF-03 | O relógio é o `TimeProvider` injetado, e o domínio recebe a data como parâmetro. `DateTime.Now` e `DateTime.UtcNow` não são usados. | Essencial |
| RNF-04 | Um padrão de projeto só entra quando resolve um problema real do sistema (seção 6.2). | Importante |

A `Application` usa o pacote do EF Core, porque `IAppDbContext` expõe `DbSet`. É uma concessão consciente: evita repositórios que só repassariam chamadas.

### 6.2 Padrões esperados

| Padrão | Onde | Por quê |
|---|---|---|
| Factory (método estático) | `Ticket.Abrir`, `Usuario.Criar` | Não existe objeto inválido |
| Repository e Unit of Work | `DbSet` e `DbContext`, atrás de `IAppDbContext` | O EF Core já implementa os dois |
| Options | `JwtOptions` | Configuração tipada e validada ao iniciar |
| Chain of Responsibility | Middlewares e interceptors do Axios | Autenticação e erros num lugar só |
| Observer | Evento `TicketResolvido` | Reagir sem o `Ticket` conhecer quem reage |
| CQRS leve | EF Core para escrever, Dapper para o painel | Cada lado usa a ferramenta adequada |

### 6.3 Dados

| ID | Requisito | Prioridade |
|---|---|---|
| RNF-05 | SQL Server com EF Core. O esquema é criado e alterado **só** por migrations. | Essencial |
| RNF-06 | O painel usa Dapper, atrás da interface `IPainelConsulta` da `Application`, com SQL parametrizado e suporte a cancelamento. | Importante |
| RNF-07 | Nenhum SQL é montado juntando texto do usuário. | Essencial |
| RNF-08 | Consultas de leitura não rastreiam entidades e trazem só as colunas usadas. Fora do login, nenhuma delas traz o hash da senha. Para alterar o usuário, ele pode vir junto. | Essencial |
| RNF-09 | Listar usa no máximo 2 comandos SQL, e o detalhe também, qualquer que seja o número de itens (sem N+1). | Importante |
| RNF-10 | Dois atendentes alterando o mesmo chamado ao mesmo tempo: o segundo recebe 409 (coluna `rowversion`). | Bônus |
| RNF-11 | O banco garante as regras: e-mail único, chaves estrangeiras, tamanhos máximos e índices para os filtros da lista. | Essencial |
| RNF-12 | Em desenvolvimento, a API aplica as migrations e cria um usuário de cada perfil e pelo menos 12 chamados variados, com situações do cenário da seção 1 e incluindo atrasados. | Importante |

### 6.4 Segurança

| ID | Requisito | Prioridade |
|---|---|---|
| RNF-13 | Senhas guardadas só como hash com salt. Senha, hash e token nunca aparecem em log nem em resposta, exceto o token no login e no cadastro. | Essencial |
| RNF-14 | JWT assinado (HS256) com chave de pelo menos 32 caracteres, expiração de 2 horas e validação de emissor, audiência e assinatura. | Essencial |
| RNF-15 | Nenhum segredo no repositório: chave do JWT e senha do banco vêm de user-secrets, variável de ambiente ou `.env` ignorado pelo git. Há um `.env.example` sem valores reais. Sem a chave, a API não inicia. | Essencial |
| RNF-16 | CORS liberado só para as origens configuradas. | Essencial |

### 6.5 Front-end

| ID | Requisito | Prioridade |
|---|---|---|
| RNF-17 | Vue 3 com `<script setup>`, TypeScript em modo estrito, Pinia, Vue Router, Axios e Vite. | Essencial |
| RNF-18 | Toda tela que busca dados trata quatro situações: carregando, vazio, erro e sucesso. Todo campo tem rótulo, e as telas funcionam em 375 px de largura. | Importante |
| RNF-26 | As telas seguem a WCAG 2.2, nível AA: contraste, uso só com o teclado, foco visível, erro ligado ao campo e avisos lidos pelo leitor de tela. Cada tela tem o seu título na aba. | Importante |

**Telas:** `/login`, `/cadastro`, `/tickets`, `/tickets/novo`, `/tickets/:id` e `/painel` (só atendente). Com o RF-11, também `/usuarios` (só Admin). Endereço desconhecido leva a `/tickets`.

### 6.6 Operação e qualidade

| ID | Requisito | Prioridade |
|---|---|---|
| RNF-19 | `/health` responde 200 quando a API está no ar. | Importante |
| RNF-20 | `docker compose up --build` sobe banco, API e front. A API espera o banco ficar pronto. | Importante |
| RNF-21 | A cada push, o GitHub Actions compila e roda os testes do back e do front. | Importante |
| RNF-22 | Avisos do compilador C# contam como erro, e a checagem de tipos do front passa. | Essencial |
| RNF-23 | `README.md` com o cenário, o que o sistema faz, imagens, como rodar e as decisões de arquitetura. | Importante |
| RNF-24 | `CLAUDE.md` curto, com comandos, arquitetura e convenções do projeto. | Importante |
| RNF-25 | `.gitignore` versionado, cobrindo `bin/`, `obj/`, `node_modules/`, `dist/` e `.env`. | Essencial |

## 7. Testes

| Tipo | O que precisa estar coberto | Prioridade |
|---|---|---|
| **Unitário** (xUnit) | As 4 prioridades da RN-01; antes, no instante e depois do prazo (RN-02); as 8 mudanças permitidas e todas as proibidas (RN-03); RN-04, RN-05 e RN-06; `Email` válido, inválido, igual e normalizado (RN-08) | Essencial |
| **Integração** (`WebApplicationFactory` e Testcontainers, com SQL Server real) | O fluxo abrir, assumir e resolver; 400, 401, 403, 404, 409 e 422; cliente que não vê chamado alheio; painel com Dapper contra dados conhecidos | Importante |
| **Componente** (Vitest) | O selo de status com e sem atraso; a paginação nos limites; as ações do RF-07 por status | Importante |

Os testes não dependem do relógio da máquina nem da ordem de execução.

## 8. Fora do escopo

| Item | Motivo |
|---|---|
| .NET Core 3.1 e Vue 2 | Sem suporte oficial. O projeto usa as versões atuais. |
| Anexos, e-mail real e notificação em tempo real | Evoluções futuras |
| Recuperação de senha e refresh token | Evoluções futuras. Ao expirar o token, é preciso entrar de novo. |
| SLA em horário comercial ou pausado enquanto aguarda o cliente | Exigiria calendário e feriados |
| Microsserviços, filas e cache | Sem necessidade neste tamanho de sistema |
| MediatR e AutoMapper | As versões atuais exigem chave de licença, e o projeto não precisa delas |

**Limitação conhecida:** o token fica no `localStorage`, o que o expõe a ataques XSS. Um cookie `HttpOnly` com refresh token seria mais seguro.

## 9. Entregas

Cada entrega funciona sozinha e termina com os testes passando.

| Entrega | Conteúdo | Requisitos |
|---|---|---|
| 1. Domínio | Regras do chamado e o `Usuario`, em C# puro, com testes unitários e o CI do back | RN-01 a RN-06, RNF-01 a RNF-03, RNF-21 (back), RNF-22, RNF-25 |
| 2. API em memória | Endpoints de chamados, com um usuário fixo provisório | RF-03 a RF-08 na API, seção 4 |
| 3. Banco | SQL Server, EF Core, migrations, filtros e painel inicial | RNF-05, RNF-07 a RNF-09, RNF-11, RNF-12, RF-09 |
| 4. Acesso | Cadastro, login, perfis e erros padronizados | RF-01, RF-02, RN-07 a RN-09, RNF-13 a RNF-16 |
| 5. Domínio rico | `Email` como objeto de valor e o evento `TicketResolvido` | RN-08, RNF-04, RF-10 |
| 6. Front: acesso | Login, cadastro, sessão, rotas protegidas e o CI do front | RF-01, RF-02, RNF-17, RNF-21 (front) |
| 7. Front: telas | Lista, novo chamado, detalhe e painel | RF-03 a RF-09, RNF-18 |
| 8. Dapper e documentação | Painel com Dapper e `CLAUDE.md` | RNF-06, RNF-24 |
| 9. Publicação | Docker e README | RNF-19, RNF-20, RNF-23 |
| 10. Melhorias | Concorrência, gestão de perfis e troca de pessoa em outra aba | RNF-10, RF-11, RN-07, RF-09 |
| 11. Visual | Visual minimalista, acessibilidade e ajudas de uso em todas as telas | RNF-18, RNF-26, RF-01, RF-03 a RF-05, RF-07, RF-09 |

## 10. Pronto quando

Um requisito está pronto quando:

1. todos os seus critérios foram atendidos;
2. há teste para as regras envolvidas, e todos passam;
3. o código compila sem avisos;
4. quem escreveu consegue explicar cada linha.
