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

**Em 22/12/2026:** as Entregas 1 a 11 estão prontas. O domínio tem as regras do chamado (prazo, atraso, status, resolução,
reabertura e comentários), o usuário com perfil e o e-mail como objeto de valor. A API cadastra, entra, abre, lista, detalha,
assume, muda o status, comenta e mostra o painel, nas rotas da seção 4 dos requisitos. A lista tem filtros por status,
prioridade, módulo e atraso, busca no título e na descrição, ordem e paginação, tudo feito no SQL. Os erros saem em
`ProblemDetails`: 400, 401, 403, 404, 409, 413, 422 e 500.

Só o login, o cadastro e o `/health`, que diz se a API está no ar sem conferir o banco (RNF-19, D78), são públicos. Os dois
primeiros devolvem o Id, o nome, o perfil e o token de 2 horas, que as outras rotas
exigem e de onde o `UsuarioDoToken` lê quem é a pessoa. O cadastro cria sempre um Cliente, e a senha é guardada só como hash.
Assumir, mudar o status e ver o painel são só do atendente, definido em `Perfil.EhAtendente()`: a policy
`Politicas.Atendente` confere na rota, e `ExigirAtendente()`, de novo no caso de uso. O perfil de um usuário só muda por
`Usuario.AlterarPerfil`, que recusa quem altera o próprio (RN-09). Só o Admin,
definido em `Perfil.EhAdmin()`, lista os usuários, em `GET /api/usuarios`, e altera o perfil de outra pessoa, em
`PATCH /api/usuarios/{id}/perfil`, com a mesma conferência dupla: `Politicas.Admin` na rota e `ExigirAdmin()` no `UsuarioService`
(RF-11, D86). Ao alterar, o caso de uso lê também no banco se quem pede ainda é Admin, e o rebaixado com o token antigo recebe 403
(D85). O perfil novo vale no próximo login. O cliente só lista, vê e comenta os
chamados que abriu: no `TicketService`, todo chamado lido sai de `TicketsVisiveis()`, e o de outra pessoa recebe o mesmo 404
do inexistente. Se outra pessoa altera o chamado entre a leitura e a gravação de quem o assume ou muda o status, a coluna
`rowversion` `Versao` faz a segunda mudança receber 409, e comentar não a confere (RNF-10, D82, D83). O CORS
libera só as origens de `Cors:Origens`: em desenvolvimento, `http://localhost:5173`, e nos outros ambientes, nenhuma até alguém
configurar.

Os dados ficam no SQL Server 2022, que sobe com `docker compose up -d db` e a senha no `.env`. O `docker compose ps` o mostra como
`healthy` quando ele já responde a uma consulta (RNF-20, D79). A connection string `Default` e
a chave do token, `Jwt:Chave`, vêm dos user-secrets, e o esquema, de seis migrations. Sem a chave, a API não inicia em nenhum
ambiente. Ao iniciar em `Development`, ela aplica as migrations e, num banco vazio, cria um usuário de cada perfil, com a senha
pública `CargaDeDesenvolvimento.SenhaDeExemplo`, e 14 chamados de exemplo: por isso, rodá-la exige o banco no ar. Um banco de
desenvolvimento criado antes do passo 4.2 precisa ser recriado com `docker compose down -v`. A documentação fica em
`/scalar/v1`. Os testes de integração sobem um SQL Server próprio e exigem o Docker aberto. Eles e os unitários rodam no GitHub
Actions a cada push. O `dotnet-ef` do projeto se instala com `dotnet tool restore`.

A API também sobe no Compose, em `http://localhost:5280`, com `docker compose up --build`: a imagem sai do
`src/DeskFlow.Api/Dockerfile`, com a raiz como contexto, roda em `Development` (D76) e só inicia com o `db` em `healthy` (D79). Ali,
a chave do token vem do `JWT_CHAVE` do `.env`, sem o qual nem o `db` sobe (D81), e a connection string usa a mesma senha do `db`.

O front sobe no mesmo comando, em `http://localhost:5173` (D80): a imagem sai do `web/Dockerfile`, com o Node 24 para compilar e o
nginx para servir os arquivos. O endereço da API entra como argumento do build, o `VITE_API_URL` (D77), e o `web/nginx.conf` manda o
caminho que não é arquivo para o `index.html`, para que recarregar `/tickets/1` continue no chamado.

O `Email` só nasce por `Email.Criar`, que tira os espaços das pontas, põe em minúsculas e recusa com `DomainException` o texto
que não é só o endereço ou passa de 200 caracteres. `Email.EhValido` dá a mesma resposta sem exceção. O cadastro pergunta a ele
pelo `[EmailValido]` e recusa `Ana <ana@empresa.com>` com 400 no campo `email` (D51). No login, um texto de formato inválido
recebe o mesmo 401 de um e-mail que não existe. O `Usuario` guarda o `Email`, e a conversão do mapeamento passa pelo
`Email.Criar` também na leitura (D53). Resolver um chamado registra nele um `TicketResolvido`. Depois que o banco confirma a
gravação, o `PublicarEventosInterceptor`, registrado no `AddDbContext` do `Program.cs` (D55), limpa a lista e entrega cada evento
ao `ConviteParaPesquisaNoLog`, que registra no log o convite para a pesquisa de satisfação, com o número do chamado e a data da
resolução. Se o tratador falha, a falha vai para o log como erro, a resolução responde 204, e o convite se perde, sem nova
tentativa. A carga de desenvolvimento descarta os eventos dos exemplos (D57).

O front fica em `web/`, criado pelo create-vue com TypeScript, Vue Router, Pinia e Vitest. Há sete telas: a de login, em
`/login`, e a de cadastro, em `/cadastro`, com um link de cada uma para a outra, a lista de chamados, em `/tickets`, a de abrir
chamado, em `/tickets/novo`, o detalhe do chamado, em `/tickets/:id`, o painel, em `/painel`, e a de usuários, em `/usuarios`. As
duas primeiras são as públicas, marcadas com `meta.publica`: sem sessão, a guarda global, em `router/index.ts`, leva qualquer outra a
`/login?redirect=`, com o caminho pedido, e o login volta a ele quando é do próprio front (D60). O painel é marcado com
`meta.soAtendente`, e a mesma guarda, depois de conferir a sessão, leva o Cliente a `/tickets` (D67). A de usuários é marcada com
`meta.soAdmin`, e quem não é Admin tem o mesmo destino. Endereço desconhecido
também leva a `/tickets`. O 401 do login e o 409 do cadastro mostram o `detail` da API; o 400, cada mensagem ao lado do seu
campo; e, sem resposta da API, a tela mostra uma mensagem própria. Quem separa esses casos é o `lerErroDeFormulario`, em
`api/erros.ts`, e por isso nenhuma tela importa o Axios.

O estilo é CSS próprio (D66). O `assets/main.css` tem as cores, os espaços e os tamanhos de texto em variáveis e o estilo que se
repete: título, rótulo, campo, botão, tabela, `.campo`, `.erro`, o aviso com `role="alert"`, o `.bloco` branco, a `.marca`, que é o ícone com o
nome do sistema, e a `.tela-de-acesso`. O ícone é o `public/favicon.svg`, também usado na aba.
O botão é discreto por padrão, e a classe `principal` deixa cheio o de Entrar, Cadastrar e Abrir chamado, no máximo um por tela (D93).
A linha que separa blocos é clara, e a borda do campo, escura, para mostrar onde se digita. Links, botões e campos mostram o foco
do teclado com um contorno azul (RNF-26). O que é só do
cabeçalho, do selo, da lista, da busca, dos filtros, da paginação, do detalhe, das ações, do comentário, do perfil, da tela de
abrir chamado, do painel ou da de usuários fica no `<style scoped>` de cada um. As cores ficam nas variáveis, menos a da seta do
seletor e as do ícone, que estão no próprio desenho, e as da sombra e do fundo da janela de confirmação.

A lista mostra número, título, status, prioridade, responsável e prazo de cada chamado, na ordem da API, e o atendente vê também
o solicitante (RF-04). O título é o link para o detalhe, com o clique valendo na
célula inteira, e acima da busca fica o link para abrir chamado. Quem busca os dados é o
`composables/useListaDeTickets.ts`, pela função de `api/tickets.ts`, e a tela mostra carregando, vazio, erro ou a tabela, que
vira blocos até 60rem de largura (D69).

A página da lista fica na URL, em `?pagina=`, e a inválida conta como 1 (D65). A `PaginacaoDaLista`, em `components/`, mostra a
página atual, o total e os botões Anterior e Próxima. Além da última página, a tela vai para a última, sem deixar a que não
existe no histórico do navegador (D27). O composable busca de novo quando a página, a busca ou um filtro muda ou quando a sessão
passa a ser de outra pessoa ou de outro perfil (D70, D103), e só a última chamada muda a tela: a resposta de um pedido antigo é descartada.

Os filtros por status, prioridade, módulo e "Somente atrasados" ficam no `FiltrosDaLista`, em `components/`, e na URL, com os
nomes da API. Valem assim que mudam e voltam à página 1, e mudar de página os mantém. O componente não guarda o valor: mostra o
que o composable lê da URL e pede a mudança a ele, e por isso o Voltar do navegador muda os campos junto com a lista. O valor
desconhecido ou repetido na URL não chega à API (D65).

A busca fica no `BuscaDaLista`, em `components/`, e na URL, em `busca`. Só vale com Enter ou com o botão Buscar (D68), mantém os
filtros e volta à página 1, e o campo vazio a tira da URL. O componente guarda o texto enquanto a pessoa digita e o troca quando
a busca da URL muda, como no Voltar do navegador. O front não limita o tamanho: acima de 120 caracteres, a API recusa com 400, e
a mensagem dela aparece ao lado do campo, sem lista nem paginação.

O detalhe, na `DetalheDoTicketView`, mostra todos os campos do `TicketResponse` e os comentários na ordem da API (RF-05), com as
quebras de linha que a pessoa digitou. Sem comentários, avisa que não há nenhum. A rota só aceita número e o entrega à tela
convertido: `/tickets/abc` conta como endereço desconhecido. Quem busca os dados é o `composables/useDetalheDoTicket.ts`, de novo
a cada troca do número e quando a sessão passa a ser de outra pessoa ou de outro perfil (D90, D103). Ao sair, não busca nada.
Todo 404 vira `Chamado não encontrado.`, com ou sem `detail`, e por isso o chamado de outra pessoa e o que não existe têm o mesmo
texto (RN-07). Quem reconhece o 404 é o `ehNaoEncontrado`, em `api/erros.ts`.

Abrir chamado, na `NovoTicketView`, pede título, descrição, módulo e prioridade (RF-03) e leva ao detalhe do número que veio no
201. O front não valida nada: a opção que ninguém escolheu vai como `null`, e a API devolve juntos os erros de todos os campos. O
botão fica desabilitado do envio até a tela trocar, para que dois cliques não abram dois chamados, e só o erro o libera, com o
que foi digitado ainda nos campos. O módulo e a prioridade ficam lado a lado quando cabem.

No login, no cadastro, na abertura, no comentário e na busca da lista, cada campo fica no `CampoDoFormulario`, em `components/`, que mostra
o rótulo, a dica e os erros e os liga ao campo com `aria-describedby` e `aria-invalid` (RNF-26). A dica diz o tamanho aceito do título e
da senha do cadastro (D101). No login, no cadastro e na abertura, depois do 400, o `composables/useFocoNoErro.ts` leva o foco ao primeiro campo com erro, na ordem da tela. Durante o envio, o botão
fica desabilitado e muda o texto, como em `Entrando...`.

O login e o cadastro ficam num bloco centralizado na largura, com o nome DeskFlow em cima, que não é título e some quando já há
sessão, porque o cabeçalho o mostra (D104). O estilo das duas é a classe `.tela-de-acesso`, no `main.css`.

Na lista, a tabela usa a letra pequena e linhas baixas, e a busca e os filtros têm menos respiro, com a classe `.compacto`, do
`main.css`. "Abrir chamado" é um link com a aparência do botão principal, dada pelas classes `.botao` e `.principal` (D93).

Limpar filtros tira da URL a busca, os filtros e a página, e só aparece com algum filtro ativo: ao lado dos filtros e, na lista vazia,
também junto do aviso (D100). Como o botão some, o foco vai ao `h1`. O aviso de carregando e o de lista vazia ficam no mesmo elemento com
`role="status"`, que continua na tela sem texto. No detalhe, "Voltar aos chamados" lê do histórico do Vue Router o endereço anterior: se for
o da lista, volta com os filtros e a página; se não, vai a `/tickets`.

No detalhe, a partir de 56rem de largura, a descrição, os comentários e o campo de comentar ficam à esquerda, e o status, as ações e os
dados, à direita. Abaixo disso, é uma coluna só, com o status, as ações e os dados antes da conversa, que é também a ordem do HTML. O
botão cheio é o da ação principal do status (D93), marcada na tabela do `AcoesDoTicket`.

Comentar fica no detalhe, no `FormularioDeComentario`, em `components/` (RF-08). Ele chama a API e entrega à tela o comentário
que veio no 201, e o `adicionarComentario`, do `useDetalheDoTicket`, o põe no fim da lista, sem buscar o chamado de novo. No
sucesso, o campo fica vazio, e um `role="status"` diz que o comentário foi adicionado; no erro, o texto continua nele. Nos dois casos, o
foco volta ao campo (D105). Até a resposta, o botão fica desabilitado e o campo, só para
leitura. Um comentário e uma ação do chamado não esperam a API ao mesmo tempo (D71): enquanto a ação e a nova busca dela não
terminam, o botão Comentar fica desabilitado, mas o campo não, e enquanto o comentário espera, as ações ficam desabilitadas. Em
chamado Fechado, o formulário não aparece (RN-06), e se outra pessoa o fechou com a tela aberta, a mensagem do 422 aparece nele.
Trocar de chamado desmonta o formulário, e a resposta que chega depois não entra na lista do outro.

Assumir e mudar o status ficam no detalhe, no `AcoesDoTicket`, em `components/`, que mostra só ao atendente as ações da tabela do
RF-07 no status atual. "Assumir para mim" aparece quando o Id do responsável não é o da sessão (D64). O componente só pede a ação:
quem chama a API é o `useDetalheDoTicket`, que depois do 204 busca o chamado de novo, sem voltar ao carregando, para não perder um
comentário começado. O 422 quer dizer que outra pessoa mudou o chamado antes, e o 409, que mudou ao mesmo tempo (RNF-10, D84): nos
dois, a tela mostra a mensagem da API e também busca de novo, sem repetir a ação. Quem os reconhece são o `ehRegraViolada` e o
`ehConflito`, em `api/erros.ts`. Os outros erros só mostram a mensagem. Os botões ficam
desabilitados até a nova busca terminar. Aí, se o foco se perdeu com o botão, ele vai para o status, que o leitor de tela lê
(D105). A resposta que chega depois de trocar de chamado, de pessoa ou de perfil é descartada.

Fechar é a única ação que pede confirmação (D99). O `AcoesDoTicket` põe na tela a `ConfirmacaoDeFechamento`, um `<dialog>` aberto com
`showModal`, com o foco em Cancelar, e só pede o fechamento depois de Fechar chamado. Trocar de chamado ou de pessoa desmonta a janela. O
`jsdom` não tem o `showModal`, e os testes usam o substituto de `src/__tests__/substitutoDoDialog.ts`, carregado pelo `vitest.config.ts`.

O painel, na `PainelView`, mostra a quantidade de cada um dos cinco status, na ordem da API, e o total de atrasados, numa linha
só dele, porque o chamado atrasado já está contado em um dos status (RF-09). Sem nenhum chamado, cada número é zero, sem mensagem
no lugar. Cada número é um link para a lista já filtrada, inclusive o zero (D96), e o clique vale no bloco inteiro. O total de
atrasados fica em vermelho quando passa de zero. O `aria-label` diz aonde
ele leva. Quem busca os números é o `composables/usePainel.ts`, ao abrir a tela e quando a sessão passa a ser de outro atendente.
Se quem entrou em outra aba é Cliente, mesmo sendo a mesma pessoa com o perfil novo, ela vai a `/tickets` (D91). A resposta pedida
pela pessoa anterior é descartada, e ao sair não busca nada.

Os usuários, na `UsuariosView`, aparecem com nome, e-mail e perfil, na ordem da API (RF-11), na mesma tabela da lista de
chamados, com o estilo no `main.css`, que vira blocos até 60rem de largura. Quem busca a lista é o `composables/useUsuarios.ts`, de novo quando a sessão passa a ser de outro Admin. Se quem entrou em
outra aba não é Admin, mesmo sendo a mesma pessoa com o perfil novo, a lista sai da tela e ela vai a `/tickets` (D92). A resposta
pedida pela pessoa anterior é descartada.

Alterar o perfil fica em cada linha, no `PerfilDoUsuario`, em `components/`, com um seletor e o botão Salvar (D87). A linha de quem
entrou mostra só o texto (RN-09). O componente chama a API e, depois do 204, avisa a tela, e o `trocarPerfil`, do `useUsuarios`,
põe o perfil novo na lista, sem buscá-la de novo. A linha diz que ele vale no próximo login da pessoa. No erro, mostra a mensagem, e o
seletor volta ao perfil gravado. Até a resposta, o seletor e o botão da linha ficam desabilitados.

Os textos de status, prioridade e módulo ficam em
`textos/chamado.ts`, os de perfil, em `textos/usuario.ts`, e o `type-check` acusa o valor que ficar sem texto. O `formatarData`, em `textos/data.ts`, mostra a data da
API no fuso do navegador, em `pt-BR`. O `SeloDeStatus` mostra o nome do status na cor do texto, com um ponto de
cor ao lado (D106), e, no chamado atrasado, a palavra Atrasado em vermelho (RF-04). O painel usa o mesmo selo. Os testes do front rodam no fuso de São Paulo, fixado no `vitest.config.ts`.

A store da sessão, em `stores/sessao.ts`, é a única que mexe no `localStorage`: guarda a resposta do login e do cadastro na
chave `deskflow.sessao`, a lê de volta ao ser criada e a apaga ao sair (D59). O `ehAtendente` dela diz se quem entrou é Agente ou
Admin, e o `ehAdmin`, se é Admin. Os dois decidem só o que a tela mostra: quem protege os dados é a API. O cabeçalho só aparece com sessão, com o nome DeskFlow, o menu, o nome de
quem entrou e o botão Sair, que leva a `/login` sem avisar a API. O menu tem Chamados para todos, Painel só para atendente e Usuários só para Admin.
O item da tela atual leva o `aria-current` e um traço embaixo, e o detalhe e a abertura contam como Chamados (D94). O título da aba
sai do `meta.titulo` de cada rota, em `router/index.ts`. Ao trocar de tela, o `App.vue` leva o foco ao `h1`; no detalhe, ele espera
no `main` até o chamado chegar. Mudar só o filtro ou a página não mexe no foco (RNF-26).
Quando a sessão muda em outra aba, o `App.vue` manda a store
relê-la e, se não sobrou nenhuma, leva ao login com a tela atual no `redirect` (D63). A instância do Axios, em `api/http.ts`, lê
o endereço da API do `VITE_API_URL`, definido no `web/.env.development` (D58), e põe o token em toda requisição. Quando a API
recusa esse token com 401, o interceptor de resposta apaga a sessão, leva ao login do mesmo jeito e repassa o erro a quem
chamou; o 401 das rotas de `/api/auth` é senha errada e fica de fora. No GitHub Actions, o job `front` testa e
compila a cada push, ao lado do `back`, e o `build` inclui o `type-check`, em modo estrito.

O painel é consultado com o Dapper, numa consulta agregada só, atrás da `IPainelConsulta` (RF-09, RNF-06). O `CLAUDE.md` resume os
comandos, a arquitetura e as convenções em 107 linhas, que é o teto dele (RNF-24, D75). O `README.md` da raiz
apresenta o projeto e diz como rodá-lo, com as imagens dos chamados de exemplo em `docs/imagens/` (RNF-23).
Requisitos na versão 1.7 e cento e seis decisões confirmadas em [decisoes.md](decisoes.md).
Todas as entregas da seção 9 dos requisitos estão prontas.

**Próximo passo:** nenhum definido. Trabalho novo começa por um requisito e uma entrega novos.

## Entregas

O conteúdo de cada uma está na seção 9 dos requisitos.

| Entrega | Status | Não faz parte |
|---|---|---|
| 1. Domínio | `PRONTO` em 18/12/2026 | Banco, HTTP, `Email` como objeto de valor, eventos |
| 2. API em memória | `PRONTO` em 19/12/2026 | Banco, login (usuário fixo provisório), painel |
| 3. Banco | `PRONTO` em 20/12/2026 | Dapper, login, `rowversion` |
| 4. Acesso | `PRONTO` em 20/12/2026 | Gestão de perfis, refresh token |
| 5. Domínio rico | `PRONTO` em 20/12/2026 | E-mail de verdade, outbox |
| 6. Front: acesso | `PRONTO` em 20/12/2026 | Telas de chamado |
| 7. Front: telas | `PRONTO` em 21/12/2026 | Gestão de perfis |
| 8. Dapper e documentação | `PRONTO` em 22/12/2026 | Dapper fora do painel |
| 9. Publicação | `PRONTO` em 22/12/2026 | Hospedagem na nuvem |
| 10. Melhorias | `PRONTO` em 22/12/2026 | O que está na seção 8 dos requisitos |
| 11. Visual | `PRONTO` em 22/12/2026 | Tema escuro, biblioteca de componentes, mudança na API |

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
| 2.11 | Fechar a entrega | `PRONTO` |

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

## Entrega 3, passo a passo

Um commit por passo. Em cada um, o teste vem antes do código, e o passo só termina com `dotnet test` verde e sem
avisos. A partir do 3.2, os testes de integração usam um SQL Server de verdade e exigem o Docker aberto (D21). Migration
commitada não muda mais: cada passo que mexe no esquema cria a sua. Rota ou parâmetro novo ganha um exemplo no arquivo
`.http`. Nenhuma rota confere perfil nem visibilidade: 401, 403 e a RN-07 são da Entrega 4.

| # | Passo | Status |
|---|---|---|
| 3.1 | Subir o SQL Server | `PRONTO` |
| 3.2 | Criar o projeto do banco | `PRONTO` |
| 3.3 | Guardar o usuário | `PRONTO` |
| 3.4 | Guardar o chamado | `PRONTO` |
| 3.5 | Preparar o banco em desenvolvimento | `PRONTO` |
| 3.6 | Trocar a memória pelo banco | `PRONTO` |
| 3.7 | Mostrar o nome de cada pessoa | `PRONTO` |
| 3.8 | Filtrar | `PRONTO` |
| 3.9 | Filtrar os atrasados | `PRONTO` |
| 3.10 | Buscar | `PRONTO` |
| 3.11 | Painel inicial | `PRONTO` |
| 3.12 | Chamados de exemplo | `PRONTO` |
| 3.13 | Fechar a entrega | `PRONTO` |

### 3.1 Subir o SQL Server

- **Fazer:** um `docker-compose.yml` na raiz, só com o serviço `db`: SQL Server 2022, a porta 1433 aberta apenas para a
  própria máquina e um volume, que guarda os dados fora do contêiner. A senha vem do `.env`, que o git ignora, e o
  `.env.example` mostra o nome da variável, sem valor real (RNF-15).
- **Testar:** à mão, porque ainda não há código: depois de `docker compose up -d db`, uma consulta com o usuário `sa`
  responde. Com senha fraca, o contêiner para sozinho em segundos, e o motivo aparece em `docker compose logs db`.
- **Não faz parte:** a API e o front no compose e a espera pelo banco, que são da Entrega 9 (RNF-20).
- **Pronto quando:** um banco criado à mão continua lá depois de `docker compose down` e `docker compose up -d db`, e o
  `git status` não mostra o `.env`.
- **Commit:** `build: sobe o SQL Server com Docker Compose`

### 3.2 Criar o projeto do banco

- **Fazer:** `src/DeskFlow.Infrastructure` (`classlib`), que referencia a `Application` e é referenciado pela `Api`
  (RNF-01), com um `AppDbContext` ainda sem tabelas, registrado no `Program.cs`. A connection string vem inteira dos
  user-secrets (RNF-15). Os pacotes do EF Core e a ferramenta `dotnet-ef` ficam na 10.0.16, como os outros do projeto: a
  11 exige o .NET 11, e a 10.0.10 traz uma dependência com vulnerabilidade conhecida, que aqui vira erro de compilação.
- **Testar:** direto no `AppDbContext`, sem passar pela API. Com o Testcontainers, um contêiner só atende a execução
  inteira e entrega um banco novo a quem pedir (D36). O teste abre a conexão e confere que o servidor é o SQL Server 2022.
- **Não faz parte:** tabela, migration e mudança no `TicketService`: a API continua em memória.
- **Pronto quando:** os testes da Entrega 2 continuam verdes, e o CI também. O `ci.yml` não deve precisar mudar, porque a
  máquina `ubuntu-latest` do GitHub já vem com o Docker. Quem confirma é o push deste passo.
- **Commit:** `build: cria o projeto do banco e os testes com SQL Server`

### 3.3 Guardar o usuário

- **Fazer:** o mapeamento do `Usuario` com Fluent API, sem mexer no domínio, e a primeira migration, `CriaUsuarios`
  (RNF-05). Nome até 100 e e-mail até 200, com índice único (RN-08, RNF-11); hash com tamanho máximo, mas com folga,
  porque o formato dele é da Entrega 4; perfil como texto.
- **Testar:** com as migrations aplicadas num banco novo, um contexto grava e **outro** lê, porque o mesmo contexto
  devolveria o objeto que já tem na memória. O banco recusa um segundo usuário com o mesmo e-mail e um nome com 101
  caracteres.
- **Não faz parte:** o 409 do e-mail repetido e o hash de verdade, da Entrega 4, e o `Email` como objeto de valor, da
  Entrega 5.
- **Pronto quando:** você leu o SQL da migration, com `dotnet ef migrations script`, antes de commitar.
- **Commit:** `feat(usuarios): guarda o usuário no banco`

### 3.4 Guardar o chamado

- **Fazer:** o `Id` do `Ticket`, gerado pelo banco (D19), o mapeamento do `Ticket` e do `Comentario` e a migration
  `CriaChamados`. Título até 120, descrição até 4000 e comentário até 2000 (D11, RNF-11); status e módulo como texto;
  prioridade como número, porque a lista ordena por ela; a chave do comentário só no mapeamento (D37). As chaves
  estrangeiras de solicitante, responsável e autor não criam propriedade do tipo `Usuario` no domínio.
- **Dois padrões do EF Core não servem:** o número do chamado na tabela de comentários nasce aceitando nulo, e as chaves
  obrigatórias nascem com exclusão em cascata. Juntas, elas abrem dois caminhos do usuário até o comentário, direto e
  pelo chamado, e o SQL Server recusa criar a tabela. Como nada é excluído no sistema, `Restrict` resolve.
- **Testar:** um chamado assumido, resolvido e com dois comentários volta igual em outro contexto; o número só existe
  depois de salvar; o banco recusa um solicitante que não existe e um título com 121 caracteres. Um chamado recusado
  pelo banco gasta o número dele, então a sequência pode pular.
- **Pronto quando:** os testes do domínio passam sem mudança, e não existe `DbSet<Comentario>`.
- **Commit:** `feat(tickets): guarda o chamado e os comentários no banco`

### 3.5 Preparar o banco em desenvolvimento

- **Fazer:** ao iniciar em `Development`, a API aplica as migrations e, se não houver nenhum usuário, cria um de cada
  perfil (RNF-12). Ana Souza é a Agente, com o Id do `UsuarioFixo` (D30), e todos guardam o marcador no lugar do hash
  (D29). A carga fica na `Infrastructure` e recebe esse Id do `Program.cs`, porque ela não pode conhecer a `Api` (RNF-01).
- **Testar:** a API sobe duas vezes no mesmo banco, e continuam três usuários, um de cada perfil, com a Ana no Id certo;
  em outro ambiente, ela não cria nem o banco.
- **Ajustar:** nos testes, a API sobe em `Development` por padrão, e esse ambiente lê os user-secrets: a partir daqui,
  eles mexeriam no seu banco de desenvolvimento. `ApiDeTeste` e `ErrosTests` passam a usar um ambiente próprio, e os
  testes de documentação que precisam de `Development` recebem um banco do contêiner.
- **Não faz parte:** os chamados de exemplo, do passo 3.12, e as migrations fora de desenvolvimento, da Entrega 9.
- **Pronto quando:** `dotnet test` fica verde com o `db` do compose parado, o que prova que nenhum teste depende dele.
- **Commit:** `feat: prepara o banco ao iniciar em desenvolvimento`

### 3.6 Trocar a memória pelo banco

- **Fazer:** o `IAppDbContext`, na `Application`, que passa a usar o pacote do EF Core (D10). O `TicketService` lê e
  grava por ele, com métodos assíncronos que repassam o `CancellationToken`, e a `TicketsEmMemoria` é apagada (D18). A
  ordem e a paginação da lista passam para o SQL (D22). É o maior passo da entrega, porque os seis casos de uso mudam
  juntos: um chamado aberto no banco não existe para uma lista em memória.
- **Testar:** um chamado aberto numa API aparece em outra, que sobe depois com o mesmo banco. É o teste que a memória não
  passa.
- **Ajustar:** cada `ApiDeTeste` cria o seu banco, aplica as migrations e grava a Ana antes do primeiro pedido (D30, D36).
- **Não faz parte:** o nome das outras pessoas, do passo 3.7, e os filtros, do 3.8 em diante.
- **Pronto quando:** os testes da Entrega 2 passam sem mudar nenhuma conferência, inclusive o da página enorme, que
  estouraria o `int`, e o dos 200 chamados abertos ao mesmo tempo. Pelo Scalar, os chamados sobrevivem a reiniciar a API.
- **Commit:** `feat(tickets): guarda os chamados da API no banco`

### 3.7 Mostrar o nome de cada pessoa

- **Fazer:** solicitante, responsável e autor com o nome lido do banco (D23), no lugar do `CriarPessoa` provisório. Lista
  e detalhe saem de projeções para os DTOs, sem rastrear entidades e só com as colunas usadas (RNF-08), em no máximo 2
  comandos SQL cada (RNF-09). Chamar `ticket.EstaAtrasado` dentro da projeção carrega o chamado inteiro: a regra continua
  no domínio, mas precisa de uma forma que receba só o status e o prazo.
- **Testar:** um chamado aberto, assumido e comentado por pessoas diferentes mostra os três nomes certos. Ele é gravado
  pelo `AppDbContext`, porque a API só tem um usuário. Com 1 e com 30 chamados, cada um de uma pessoa, lista e detalhe
  usam no máximo 2 comandos, e o SQL da lista não cita `Descricao` nem `SenhaHash`. Quem conta é um
  `DbCommandInterceptor` do projeto de testes, ligado com `ConfigureDbContext`, sem mudar o código da API.
- **Pronto quando:** nenhum nome da lista nem do detalhe vem do usuário atual.
- **Commit:** `feat(tickets): mostra o nome de cada pessoa no chamado`

### 3.8 Filtrar

- **Fazer:** `status`, `prioridade` e `modulo` em `GET /api/tickets`, que podem ser combinados (RF-04), e a migration com
  um índice para cada um (RNF-11). O da prioridade inclui o prazo, na mesma ordem da lista. Na URL, vale só o nome exato,
  uma vez por filtro, com um model binder próprio (D35).
- **Testar:** cada filtro sozinho e os três juntos; `total` e `totalPaginas` contam só o que passou pelo filtro; filtro
  vazio, como `?status=`, não filtra, que já é o padrão do ASP.NET Core. `alta`, `2`, `99`, `Baixa,Media` e o filtro
  repetido devolvem 400, com o nome do campo e a mensagem em português.
- **Não faz parte:** mais de um valor por filtro.
- **Commit:** `feat(tickets): filtra por status, prioridade e módulo`

### 3.9 Filtrar os atrasados

- **Fazer:** o filtro `somenteAtrasados` (RF-04), com a regra do atraso em forma de `Expression` no `Ticket`, ao lado de
  `EstaAtrasado` (D31), e a migration com o índice do prazo (RNF-11).
- **Testar:** nos testes unitários, as formas da regra dão a mesma resposta nos cinco status, antes, no instante exato e
  depois do prazo (RN-02). Na API, a lista traz só os atrasados, também junto com outro filtro, e vem vazia com
  `status=Resolvido`; `somenteAtrasados=abc` devolve 400.
- **Commit:** `feat(tickets): filtra os chamados atrasados`

### 3.10 Buscar

- **Fazer:** o parâmetro `busca`, que procura no título e na descrição (RF-04) sem os espaços das pontas (D38), e a
  migration que declara a collation das duas colunas (D32). O texto vai sempre como parâmetro (RNF-07). O `Contains` do
  LINQ já faz isso e trata `%` e `_` como texto comum. Mais de 120 caracteres devolvem 400 (D39).
- **Testar:** acha no título e na descrição, com as maiúsculas trocadas; `nao` não acha `não`; `%`, `_` e `' OR 1=1 --`
  são só texto, e não trazem a lista inteira; com espaços em volta, acha igual, e só com espaços, não filtra; junto com
  um filtro, valem os dois; com 120 caracteres, o texto não é cortado, e com 121, a resposta é 400.
- **Não faz parte:** um índice para a busca, que procura no meio do texto e não o aproveitaria.
- **Commit:** `feat(tickets): busca no título e na descrição`

### 3.11 Painel inicial

- **Fazer:** o `GET /api/painel` (RF-09), no formato da D34. `IPainelConsulta` nasce na `Application`, e a
  `Infrastructure` a implementa com EF Core (D33). Os números saem de uma consulta agregada só, com a regra do atraso do
  passo 3.9.
- **Testar:** sem chamados, os cinco status vêm com zero, na ordem do fluxo; com chamados conhecidos, cada quantidade e o
  total de atrasados batem; resolvido depois do prazo não conta como atrasado, nem quem está no instante exato dele; a
  requisição usa um comando SQL.
- **Não faz parte:** o Dapper, da Entrega 8, o 403 para o cliente, da Entrega 4, e a tela, da Entrega 7.
- **Commit:** `feat(painel): conta os chamados por status e os atrasados`

### 3.12 Chamados de exemplo

- **Fazer:** em desenvolvimento, num banco sem chamados, pelo menos 12, com situações do cenário dos requisitos (RNF-12).
  Eles nascem pelos métodos do `Ticket`, com momentos no passado contados do `TimeProvider`: assim nenhum exemplo tem um
  estado que a regra proíbe.
- **Testar:** subindo em `Development` num banco novo, há pelo menos 12 chamados, com os cinco status, as quatro
  prioridades, mais de um solicitante e algum atrasado; subir de novo não cria outros.
- **Pronto quando:** depois de `docker compose down -v`, que apaga o volume, subir o banco e rodar a API já mostra a lista
  e o painel com dados variados.
- **Commit:** `feat(tickets): cria chamados de exemplo em desenvolvimento`

### 3.13 Fechar a entrega

- Conferir que o `Domain` não tem pacote nem referência, que o único pacote da `Application` é o do EF Core (RNF-01), que
  o esquema só muda por migration (RNF-05), que nenhum SQL é montado com texto (RNF-07) e que não há `DateTime.Now`
  (RNF-03).
- Percorrer pelo Scalar, num banco recriado: filtros combinados, busca, painel e o fluxo do chamado, com a API reiniciada
  no meio.
- Marcar em `requisitos.md` só o critério atendido por inteiro. O que depende de tela, login ou Dapper continua aberto.
- Pedir a revisão da entrega. O teste de quem **não** pode usar a rota continua para a Entrega 4, com o login.
- Corrigir o que a revisão apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega do banco`

## Entrega 4, passo a passo

Um commit por passo. Em cada um, o teste vem antes do código, e o passo só termina com `dotnet test` verde e sem avisos.
Rota nova ganha um exemplo no arquivo `.http`. Até o 4.9, quem entra ainda vê os chamados de todos.

| # | Passo | Status |
|---|---|---|
| 4.1 | Provar os limites do banco | `PRONTO` |
| 4.2 | Guardar a senha como hash | `PRONTO` |
| 4.3 | Gerar o token | `PRONTO` |
| 4.4 | Entrar | `PRONTO` |
| 4.5 | Cadastrar-se | `PRONTO` |
| 4.6 | Tirar o usuário fixo dos testes | `PRONTO` |
| 4.7 | Exigir login | `PRONTO` |
| 4.8 | Restringir as ações de atendente | `PRONTO` |
| 4.9 | Mostrar só os próprios chamados | `PRONTO` |
| 4.10 | Liberar o front por CORS | `PRONTO` |
| 4.11 | Fechar a entrega | `PRONTO` |

### 4.1 Provar os limites do banco

- **Fazer:** só testes, para o que a Entrega 3 deixou sem prova no RNF-11.
- **Testar:** os quatro índices dos filtros existem, com as colunas esperadas; o banco recusa um responsável e um autor de
  comentário que não existem, uma descrição com 4001 caracteres, um comentário com 2001 e um e-mail com 201. Cada recusa
  confere o número do erro do SQL Server, como os testes que já existem.
- **Não faz parte:** mudança em `src/` ou migration.
- **Pronto quando:** tirar um índice ou um tamanho do mapeamento, só para conferir, deixaria algum teste vermelho.
- **Commit:** `test: prova os índices, as chaves e os tamanhos do banco`

### 4.2 Guardar a senha como hash

- **Fazer:** a interface que gera e confere o hash, na `Application`, e a implementação, em `Infrastructure/Seguranca`
  (RNF-13, D40). A carga de desenvolvimento troca o marcador `sem-hash` (D29) pelo hash da senha de exemplo (D45).
- **Testar:** a mesma senha gera dois hashes diferentes, por causa do salt, e os dois conferem; senha errada não confere; em
  `Development`, o hash dos três usuários de exemplo confere com a senha de exemplo.
- **Não faz parte:** o login, do passo 4.4, e os limites da senha, do 4.5.
- **Pronto quando:** `sem-hash` não existe mais no código, e o banco de desenvolvimento foi recriado com
  `docker compose down -v`. A carga só roda num banco vazio: num antigo, o marcador continuaria lá, e conferi-lo lança
  `FormatException`, o que daria 500 no login.
- **Commit:** `feat(acesso): guarda a senha só como hash`

### 4.3 Gerar o token

- **Fazer:** `JwtOptions` (seção 6.2 dos requisitos), com chave, emissor e audiência, validada ao iniciar; e o gerador do
  token, com a interface na `Application` e a implementação na `Infrastructure`, em HS256 e com validade de 2 horas contadas
  do `TimeProvider` (RNF-14, D41, D42). A chave vem dos user-secrets (RNF-15). Emissor e audiência, que não são segredo,
  ficam no `appsettings.json`.
- **Testar:** o token traz o Id, o nome, o perfil, o emissor e a audiência, e vence 2 horas depois do relógio de teste. Sem
  chave ou com 31 caracteres, a API não inicia, e o erro diz qual configuração corrigir sem mostrar o valor; com 32, inicia.
- **Ajustar:** `ApiDeTeste` e `ApiComBanco` passam uma chave só de teste. Sem ela, os testes que sobem a API param, inclusive
  no CI, que não tem user-secrets.
- **Não faz parte:** conferir o token nas requisições, do passo 4.7.
- **Pronto quando:** `dotnet run` sem a chave para com uma mensagem clara.
- **Commit:** `feat(acesso): gera o token de acesso`

### 4.4 Entrar

- **Fazer:** o `POST /api/auth/login` (RF-02), que devolve o token, o nome e o perfil. Uma exceção nova da `Application`, de
  login incorreto, vira 401 no `GlobalExceptionHandler` e entra na tabela de erros de `.claude/rules/camadas-e-dominio.md`.
  `Perfil` entra nos conversores de enum. O e-mail passa pela mesma normalização do `Usuario.Criar` (RN-08), sem copiar a
  regra.
- **Testar:** e-mail com maiúsculas e espaços em volta entra; e-mail inexistente e senha errada dão o mesmo 401, com o mesmo
  texto; campo ausente devolve 400; senha curta devolve 401, porque o limite de tamanho é do cadastro; os três usuários de
  exemplo entram, cada um com o seu perfil.
- **Não faz parte:** exigir o token nas outras rotas.
- **Pronto quando:** só a consulta do login lê o hash (RNF-08).
- **Commit:** `feat(acesso): entra com e-mail e senha`

### 4.5 Cadastrar-se

- **Fazer:** o `POST /api/auth/registrar` (RF-01), que grava sempre um Cliente (RN-09) e responde 200, como o login. O e-mail
  repetido lança a `ConflitoException`, que vira 409, inclusive em cadastros simultâneos (RN-08, D43).
- **Testar os dados:** nome com 100 e 101 caracteres; senha com 7, 8, 100 e 101, sem perder os espaços das pontas (D48);
  e-mail com 200, 201 e sem `@` (D44); cada campo ausente; `perfil` com `Admin` no corpo, que é ignorado.
- **Testar o e-mail repetido:** também com maiúsculas trocadas, devolve 409. Em vários cadastros simultâneos com o mesmo
  e-mail, um devolve 200, os outros devolvem 409, e nenhum devolve 500.
- **Testar o log:** nenhuma mensagem do cadastro nem do login contém a senha, o hash ou o token (RNF-13).
- **Ajustar:** o `LogDeTeste` só guarda exceções, e precisa guardar também as mensagens.
- **Não faz parte:** o `Email` como objeto de valor e o formato completo da RN-08, da Entrega 5.
- **Pronto quando:** quem se cadastra pelo Scalar consegue entrar em seguida.
- **Commit:** `feat(acesso): cadastra cliente com e-mail único`

### 4.6 Tirar o usuário fixo dos testes

- **Fazer:** `ApiDeTeste` expõe a Ana que ela já grava, e os seis arquivos de teste de chamado e de painel que criam um
  `UsuarioFixo` comparam com ela. É preparação, para o próximo passo trazer só mudança de comportamento.
- **Testar:** nenhuma conferência muda.
- **Não faz parte:** o token nos testes, do passo 4.7.
- **Pronto quando:** nos testes, só `ApiDeTeste` e `CargaDeDesenvolvimentoTests` citam `UsuarioFixo`.
- **Commit:** `test: concentra o usuário fixo num lugar só`

### 4.7 Exigir login

- **Fazer:** o `JwtBearer` valida o token (RNF-14), e o `IUsuarioAtual` passa a lê-lo. `[Authorize]` nos controllers de
  chamado e de painel, e `[AllowAnonymous]` no login e no cadastro. Saem o `UsuarioFixo` e o Id que a carga recebe do
  `Program.cs` (D20, D30). O 401 sai em `ProblemDetails`, com a mensagem em português. Scalar e `.http` passam a enviar o
  token. É o maior passo da entrega: assim que uma rota exige o token, tudo isso muda junto.
- **Três padrões não servem:** a biblioteca confere a validade pelo relógio da máquina, e não pelo `TimeProvider` (RNF-03);
  ela aceita o token por 5 minutos além das 2 horas; e, sem `UseAuthentication` e `UseAuthorization` escritos depois do
  `UseStatusCodePages`, o ASP.NET Core os põe no começo, e o 401 sai sem corpo.
- **Testar:** as sete rotas de chamado e de painel devolvem 401 sem token; um token com outra chave, outro emissor ou outra
  audiência também; ele vale até um segundo antes das 2 horas e é recusado no instante delas; o solicitante é a pessoa do
  token; uma rota inexistente continua devolvendo 404.
- **Ajustar:** `ApiDeTeste` põe o token da Ana em todo cliente pelo `ConfigureClient`, sem mudar as chamadas a
  `CreateClient` (D46). Os testes de listar, detalhar, assumir e comentar que avançam o relógio 2 horas ou mais precisam
  entrar de novo. Os dois testes do erro 500 usam o `RelogioQuebrado`, que passaria a dar 401, porque a validade lê o
  relógio: a falha precisa ser provocada em outro ponto.
- **Não faz parte:** o perfil, do passo 4.8, e a visibilidade, do 4.9.
- **Pronto quando:** `UsuarioFixo` não existe mais, e pelo Scalar dá para entrar, informar o token e abrir um chamado em nome
  de quem entrou.
- **Commit:** `feat(acesso): exige login nas rotas de chamado e no painel`

### 4.8 Restringir as ações de atendente

- **Fazer:** o `IUsuarioAtual` ganha o perfil, lido do token (D8). Assumir (RN-04), mudar o status (RF-07) e o painel (RF-09)
  ganham a policy no controller e a verificação no caso de uso, com a `AcessoNegadoException`, que vira 403. No painel, quem
  verifica é o `PainelService` (D47). A definição de atendente, Agente ou Admin, fica num lugar só.
- **Testar:** o cliente recebe 403 em `ProblemDetails` nas três rotas. Em assumir e mudar o status, a resposta é igual para o
  chamado dele, o de outra pessoa e um número inexistente, e o chamado não muda. Agente e Admin conseguem. A verificação do
  caso de uso é testada direto nele, porque pela rota a policy responde antes.
- **Não faz parte:** rota só de Admin, da Entrega 10.
- **Pronto quando:** tirar a policy de uma rota, só para conferir, ainda deixa o 403.
- **Commit:** `feat(acesso): restringe assumir, status e painel aos atendentes`

### 4.9 Mostrar só os próprios chamados

- **Fazer:** um filtro único de visibilidade (RN-07), por onde passam a lista, o detalhe e a busca usada por assumir, mudar o
  status e comentar. Ele fica na `Application`, porque o `Ticket` guarda só as RN-01 a RN-06 (seção 5 dos requisitos).
- **Testar o chamado alheio:** o cliente B recebe 404 ao ver ou comentar o chamado de A, com o mesmo texto do inexistente,
  mesmo se ele estiver Fechado: um 422 revelaria que ele existe. A continua vendo e comentando o seu, e Agente e Admin veem
  todos.
- **Testar a lista:** para B, itens, `total`, `totalPaginas`, filtros e busca só consideram os chamados dele.
- **Pronto quando:** no `TicketService`, `contexto.Tickets` só aparece no filtro e no `Add` de abrir.
- **Commit:** `feat(acesso): mostra ao cliente só os próprios chamados`

### 4.10 Liberar o front por CORS

- **Fazer:** as origens permitidas vêm da configuração (RNF-16). Em desenvolvimento, é `http://localhost:5173`, o padrão do
  Vite. Sem nenhuma configurada, nenhuma é liberada. O CORS vem antes da autenticação: sem o cabeçalho no 401, o navegador
  esconde a resposta, e a tela não saberia voltar ao login (RF-02).
- **Testar:** a requisição prévia (*preflight*) da origem configurada passa sem token e aceita `PATCH` e o cabeçalho
  `Authorization`; a de outra origem não recebe o cabeçalho de liberação; o 401 e o 500 também o levam.
- **Não faz parte:** o front, da Entrega 6, e credenciais por cookie, porque o token vai no cabeçalho.
- **Pronto quando:** trocar a origem permitida só exige mudar a configuração.
- **Commit:** `feat(acesso): libera só as origens configuradas no CORS`

### 4.11 Fechar a entrega

- Conferir as camadas (RNF-01, RNF-02), que não há segredo no repositório (RNF-15) nem `DateTime.Now` (RNF-03), e que só o
  login e o cadastro são públicos.
- Conferir, rota por rota da seção 4 dos requisitos, o teste de quem **não** pode usá-la, inclusive das rotas das Entregas 2
  e 3.
- Percorrer pelo Scalar, num banco recriado, o cadastro e os três perfis, com o 403 do painel e o 404 do chamado alheio.
- Marcar em `requisitos.md` só o critério atendido por inteiro. O que depende de tela ou do `Email` da Entrega 5 continua
  aberto.
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega do acesso`

## Entrega 5, passo a passo

Um commit por passo. Em cada um, o teste vem antes do código, e o passo só termina com `dotnet test` verde e sem avisos. A
entrega não cria rota nem migration: o e-mail continua a mesma coluna, e o evento não é gravado.

| # | Passo | Status |
|---|---|---|
| 5.1 | Criar o `Email` | `PRONTO` |
| 5.2 | Recusar o e-mail inválido no cadastro | `PRONTO` |
| 5.3 | Guardar o `Email` no `Usuario` | `PRONTO` |
| 5.4 | Registrar o evento da resolução | `PRONTO` |
| 5.5 | Tratar o evento depois de salvar | `PRONTO` |
| 5.6 | Manter a resolução quando o tratador falha | `PRONTO` |
| 5.7 | Fechar a entrega | `PRONTO` |

### 5.1 Criar o `Email`

- **Fazer:** o `Email`, no `Domain`, um `record` imutável que só nasce por um método estático (RN-08, seção 5 dos requisitos).
  Ele tira os espaços das pontas, põe em minúsculas e confere o tamanho e o formato (D50, D52). Texto inválido lança
  `DomainException`. Os passos 5.2 e 5.3 precisam também perguntar se um texto vale sem receber uma exceção.
- **Duas formas de `record` não servem:** o posicional, `record Email(string Valor)`, tem construtor público e deixa trocar o
  valor com `with`, sem conferir nada; e um `record struct` sempre pode ser criado vazio, com `default`.
- **Testar:** são recusados o texto vazio, só com espaços, `ana`, `ana@`, `@empresa.com`, `Ana <ana@empresa.com>`,
  `<ana@empresa.com>`, dois endereços separados por vírgula, um espaço no meio e 201 caracteres. Valem 200 caracteres,
  `ana+suporte@empresa.com` e `ana@empresa`, que a D50 aceita. O mesmo endereço com maiúsculas e espaços diferentes dá dois
  `Email` iguais, e as minúsculas não dependem do idioma da máquina.
- **Não faz parte:** usar o `Email` no cadastro e no `Usuario`. Até o 5.3, a normalização existe nele e em
  `Usuario.NormalizarEmail`.
- **Pronto quando:** o projeto de testes não consegue criar um `Email` sem passar pela conferência, e o `Domain` segue sem
  pacote (RNF-01).
- **Commit:** `feat(usuarios): cria o e-mail como objeto de valor`

### 5.2 Recusar o e-mail inválido no cadastro

- **Fazer:** no `CadastrarRequest`, um atributo próprio, que pergunta ao `Email` se o texto vale, no lugar do `[EmailAddress]`
  (D51), e a constante do `Email` no limite de tamanho (D52).
- **Testar:** `Diego <diego@empresa.com>` devolve 400 no campo `email`, com a mensagem de e-mail inválido. Com nome e senha
  também errados, os três erros vêm na mesma resposta.
- **Uma mensagem por erro:** o `Email` também confere o tamanho, e um atributo que só repassa a pergunta daria duas mensagens
  para 201 caracteres. O campo ausente também continua com uma só, a de obrigatório.
- **Não faz parte:** o login, do passo 5.3, que não ganha validação de formato.
- **Pronto quando:** `[EmailAddress]` não existe mais no código, e os testes do cadastro que já existiam passam sem mudar
  nenhuma conferência.
- **Commit:** `feat(acesso): recusa no cadastro e-mail que não é só o endereço`

### 5.3 Guardar o `Email` no `Usuario`

- **Fazer:** a propriedade do `Usuario` e o parâmetro de `Usuario.Criar` passam a ser `Email` (D54), com conversão de valor no
  mapeamento, que confere também na leitura (D53), e a constante no tamanho da coluna (D52). `AuthService` e
  `CargaDeDesenvolvimento` procuram a pessoa por `Email`. No login, texto de formato inválido é um e-mail que não existe, e dá o
  mesmo 401 (RF-02). Sai o `Usuario.NormalizarEmail`. É o maior passo da entrega: trocar o tipo quebra de uma vez tudo que usa o
  e-mail como texto.
- **Na consulta, compare dois `Email`:** o EF Core traduz essa comparação, mas não a do texto que está dentro dele, que compila
  e só lança exceção ao rodar.
- **Testar:** no login, `ana` e `Bruno <bruno@empresa.com>`, com a senha certa do Bruno, dão a mesma resposta da senha errada, e
  não 422; um e-mail inválido gravado por SQL lança exceção ao ser lido (D53).
- **Ajustar as chamadas:** as 26 de `Usuario.Criar`, em 9 arquivos de teste. Em `CadastrarTests` e `EntrarTests`, a constante
  `Email` esconde o tipo de mesmo nome e precisa de outro nome. Os testes de e-mail do `UsuarioTests` saem, porque os do 5.1 já
  os cobrem.
- **Ajustar as conferências:** em `GuardarUsuarioTests`, o e-mail de 201 caracteres passa a ser gravado por SQL, e o erro chega
  como `SqlException`, sem a `DbUpdateException` em volta. Em `GeradorDeTokenTests`, procure o texto do e-mail, e não o
  `ToString()` do `Email`: o de um `record` inclui o nome da classe, e o teste passaria mesmo com o e-mail no token.
- **Pronto quando:** `NormalizarEmail` não existe mais, e
  `dotnet ef migrations has-pending-model-changes -p src/DeskFlow.Infrastructure -s src/DeskFlow.Api` não acusa mudança.
- **Commit:** `refactor(usuarios): guarda o e-mail como objeto de valor`

### 5.4 Registrar o evento da resolução

- **Fazer:** o evento `TicketResolvido`, com o Id do chamado e o momento da resolução (seção 5 dos requisitos).
  `Ticket.AlterarStatus` o acrescenta a uma lista, que sai como somente leitura, e um método a limpa, para quem publicar.
- **O `Ignore` da lista vem neste mesmo commit:** sem ele no mapeamento, o EF Core trata o evento como uma tabela sem chave, e
  todo teste que usa o banco falha.
- **Testar:** resolver registra um evento, com o momento da resolução; assumir, aguardar, fechar, reabrir e uma mudança recusada
  não registram nenhum; resolver, reabrir e resolver de novo registra dois; limpar esvazia a lista. Nos testes unitários o Id é
  sempre zero, porque quem o gera é o banco (D19): o número certo é conferido no passo 5.5.
- **Não faz parte:** publicar e tratar o evento.
- **Pronto quando:** quem está fora do `Ticket` não consegue acrescentar um evento, e o comando do passo 5.3 continua sem acusar
  mudança no esquema.
- **Commit:** `feat(tickets): registra o evento da resolução`

### 5.5 Tratar o evento depois de salvar

- **Fazer:** na `Application`, a interface do tratador e a classe que registra no log o convite para a pesquisa de satisfação,
  com o número do chamado e a data da resolução (RF-10, D56). Na `Infrastructure`, o interceptor que entrega os eventos depois de
  salvar (D55). Ele limpa a lista antes de tratar, para que salvar de novo na mesma requisição não repita o convite. A carga de
  desenvolvimento descarta os eventos dos exemplos (D57).
- **Testar:** resolver pela API registra um convite, com o número certo; quando o tratador roda, outra conexão já lê o chamado
  como Resolvido; se o banco recusa a gravação, o que uma restrição `CHECK` provoca, como em `CadastrarTests`, o tratador não é
  chamado; fechar um resolvido não registra convite; subir em `Development` num banco novo também não.
- **Não faz parte:** e-mail de verdade, outbox e a falha do tratador, do passo 5.6.
- **Pronto quando:** pelo Scalar, resolver um chamado mostra o convite no terminal da API, o `TicketService` não mudou, e a
  `Application` não ganhou pacote: o `ILogger` já vem com o do EF Core.
- **Commit:** `feat(tickets): registra o convite para a pesquisa ao resolver`

### 5.6 Manter a resolução quando o tratador falha

- **Fazer:** a falha do tratador vai para o log como erro, com o número do chamado, e não sai do interceptor (RF-10).
- **Testar:** com um tratador que lança exceção no lugar do verdadeiro, resolver devolve 204, o detalhe mostra o chamado como
  Resolvido, e a exceção aparece uma vez no log. Antes do código, esse teste mostra o problema: a API responde 500, e o chamado
  já está resolvido no banco.
- **Não faz parte:** tentar de novo. O convite que falhou se perde, porque guardá-lo para depois seria o outbox.
- **Pronto quando:** cada um dos quatro critérios do RF-10 tem teste.
- **Commit:** `feat(tickets): mantém a resolução quando o tratador falha`

### 5.7 Fechar a entrega

- Conferir que o `Domain` não tem pacote nem referência, que o único pacote da `Application` é o do EF Core (RNF-01), que não há
  `DateTime.Now` (RNF-03) e que a entrega não criou migration.
- Conferir que o objeto de valor e o evento resolvem um problema que se explica em uma frase (RNF-04).
- Percorrer pelo Scalar, num banco recriado: o cadastro com e-mail inválido e com um válido, o login, e um chamado resolvido,
  reaberto e resolvido de novo, com um convite no log a cada resolução.
- Marcar em `requisitos.md` só o critério atendido por inteiro: o dos campos do RF-01 e os quatro do RF-10. O que depende de tela
  continua aberto.
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega de domínio rico`

## Entrega 6, passo a passo

Um commit por passo. O front nasce em `web/` e segue `.claude/rules/front.md`. Cada passo só termina com `npm run type-check` e
`npm run test:unit -- --run` verdes, e, a partir do 6.3, o teste vem antes do código. A entrega não muda a API: login, cadastro e
CORS existem desde a Entrega 4. A única tela protegida é uma provisória em `/tickets`, que a Entrega 7 troca pela lista.

| # | Passo | Status |
|---|---|---|
| 6.1 | Criar o projeto do front | `PRONTO` |
| 6.2 | Rodar o front no CI | `PRONTO` |
| 6.3 | Guardar a sessão | `PRONTO` |
| 6.4 | Falar com a API | `PRONTO` |
| 6.5 | Entrar | `PRONTO` |
| 6.6 | Cadastrar-se | `PRONTO` |
| 6.7 | Sair | `PRONTO` |
| 6.8 | Exigir login nas telas | `PRONTO` |
| 6.9 | Voltar ao login quando o token vence | `PRONTO` |
| 6.10 | Fechar a entrega | `PRONTO` |

### 6.1 Criar o projeto do front

- **Fazer:** na raiz, `npm create vue@latest` com o nome `web`, escolhendo TypeScript, Router, Pinia e Vitest (RNF-17). JSX,
  ESLint, Prettier e teste ponta a ponta ficam de fora, porque a stack fixada não os cita. Saem os exemplos do gerador
  (componentes, ícones, a store de exemplo e a tela `About`), e o `App.vue` fica só com o `<RouterView />`. As pastas de
  `.claude/rules/front.md` nascem com o primeiro arquivo de cada uma, porque o git não guarda pasta vazia.
- **Um teste precisa ficar:** sem nenhum arquivo de teste, `vitest --run` termina com erro. Se o gerador criou um teste de
  exemplo, ele e o que ele testa ficam até o 6.3, que traz o primeiro de verdade.
- **Testar:** os quatro comandos do front no `CLAUDE.md`.
- **Não faz parte:** sessão, telas e o endereço da API.
- **Pronto quando:** `npm run dev` abre em `http://localhost:5173`, a origem que o CORS libera; o `tsconfig` que o `type-check` usa
  tem `strict` ligado, mesmo que herdado; e `git status` não mostra `node_modules/` nem `dist/` (RNF-25).
- **Commit:** `build(web): cria o projeto do front`

### 6.2 Rodar o front no CI

- **Fazer:** no `ci.yml`, um job `front`, ao lado do `back` (D12), com o Node `24.x` (D62) e os comandos rodando em `web/`:
  `npm ci`, `npm run test:unit -- --run` e `npm run build`. Confira no `package.json` que o `build` do create-vue já roda o
  `type-check`: se rodar, um passo só para ele repetiria o trabalho.
- **Testar:** um erro de tipo, só para conferir, deixa o `npm run build` vermelho na máquina.
- **Não faz parte:** Docker, da Entrega 9.
- **Pronto quando:** no GitHub, o push deste commit mostra os jobs `back` e `front` verdes (RNF-21).
- **Commit:** `build(web): roda o front no CI`

### 6.3 Guardar a sessão

- **Fazer:** os tipos `Perfil` e `AcessoResponse` em `types/api.ts`, espelhando o DTO, e a store da sessão no Pinia, que guarda a
  resposta do login numa chave do `localStorage`, a lê de volta ao ser criada e a apaga ao sair (D59). Ela diz se há alguém
  autenticado. Sai o teste de exemplo do 6.1.
- **Testar:** entrar guarda a sessão no `localStorage`; uma store nova, como ao recarregar a página, a lê de volta; sair apaga a
  chave e a store; sem nada guardado, ninguém está autenticado; um valor que não é JSON na chave conta como sem sessão, em vez de
  derrubar o front ao carregar.
- **Não faz parte:** o token nas requisições, do 6.4, e o botão Sair, do 6.7.
- **Pronto quando:** só a store lê e escreve o `localStorage`.
- **Commit:** `feat(acesso): guarda a sessão no navegador`

### 6.4 Falar com a API

- **Fazer:** o `web/.env.development` com o `VITE_API_URL` e a exceção dele no `.gitignore` (D58); em `api/`, a instância do
  Axios com esse endereço e o interceptor de requisição, que põe `Authorization: Bearer` quando há sessão (seção 6.2 dos
  requisitos); as funções de entrar e de cadastrar; e, em `types/api.ts`, os pedidos e o `ProblemDetails`, com o `detail` e os
  `errors` por campo.
- **Declare a variável:** sem ela em `env.d.ts`, `import.meta.env.VITE_API_URL` tem o tipo `any`, que a regra do front proíbe.
- **Testar:** com o `adapter` falso (D61), a requisição leva o cabeçalho quando há sessão e não leva quando não há. Os testes
  rodam no modo `test`, que não lê o `.env.development`: não confira o endereço completo.
- **Não faz parte:** o 401, do 6.9, e o endereço no build de produção, que também não lê o `.env.development` e fica para a
  Entrega 9.
- **Pronto quando:** `git status` mostra o `web/.env.development`, que só tem o endereço (RNF-15), e nenhum arquivo fora de `api/`
  importa o Axios.
- **Commit:** `feat(acesso): envia o token nas chamadas à API`

### 6.5 Entrar

- **Fazer:** a tela `/login` (RF-02), com e-mail e senha, cada campo com rótulo (RNF-18), e a senha num campo de senha. Sucesso
  guarda a sessão e vai a `/tickets`, que ganha a tela provisória, só com um título. O 401 mostra o `detail` do `ProblemDetails`;
  o 400, cada mensagem ao lado do seu campo, pelas chaves `email` e `senha` de `errors`; sem resposta da API, uma mensagem
  própria.
- **Espere a tela reagir:** a resposta fingida é uma `Promise`. Sem `await flushPromises()`, o teste confere antes de a tela
  mudar.
- **Testar:** com as funções de `api/` trocadas por `vi.mock` (D61), o sucesso guarda a sessão e leva a `/tickets`; o 401 mostra
  a mensagem da API e não guarda nada; o 400 aparece ao lado do campo; a API fora do ar mostra a mensagem própria.
- **Não faz parte:** voltar à tela pedida, do 6.8, e validação no front: quem confere os dados é a API.
- **Pronto quando:** com a API no ar, os três usuários de exemplo entram pela tela, e a sessão aparece no `localStorage` pelas
  ferramentas do navegador.
- **Commit:** `feat(acesso): entra pela tela de login`

### 6.6 Cadastrar-se

- **Fazer:** a tela `/cadastro` (RF-01), com nome, e-mail e senha, e um link de cada tela para a outra. Sucesso guarda a sessão,
  como o login, e vai a `/tickets`: quem se cadastra já entra. O 400 mostra cada mensagem ao lado do seu campo; o 409, o `detail`.
  A leitura do `ProblemDetails` passa a ter dois usos e vai para uma função só.
- **Testar:** sucesso guarda a sessão e leva a `/tickets`; nome, e-mail e senha inválidos ao mesmo tempo mostram os três erros,
  cada um no seu campo; o 409 mostra a mensagem da API. Os testes do login continuam passando sem mudar.
- **Não faz parte:** escolher o perfil. Quem se cadastra é sempre Cliente, e a API ignora o campo (RN-09).
- **Pronto quando:** um cadastro novo pela tela entra direto, e o mesmo e-mail de novo mostra o 409.
- **Commit:** `feat(acesso): cadastra pela tela e já entra`

### 6.7 Sair

- **Fazer:** um cabeçalho, que só aparece com sessão, com o nome de quem entrou e o botão Sair (RF-02). Sair apaga a sessão e leva
  a `/login`.
- **Testar:** sem sessão, o cabeçalho não aparece; com ela, mostra o nome; clicar em Sair apaga a chave do `localStorage` e a
  store, e a rota passa a ser `/login`.
- **Não faz parte:** avisar a API. Ela não guarda sessão: o token apagado continua válido até vencer.
- **Pronto quando:** depois de sair, o `localStorage` não tem mais a sessão.
- **Commit:** `feat(acesso): sai e apaga a sessão do navegador`

### 6.8 Exigir login nas telas

- **Fazer:** as rotas `/login` e `/cadastro` são marcadas como públicas, e uma guarda global do router leva quem não tem sessão
  de qualquer outra a `/login?redirect=`, com o caminho pedido (D60). Depois de entrar, o login vai para o `redirect` quando ele
  começa com uma barra, e não com duas, e para `/tickets` em qualquer outro caso. Endereço desconhecido leva a `/tickets`
  (seção 6.5 dos requisitos).
- **O `redirect` nem sempre é texto:** a query pode trazer o parâmetro repetido, como lista, ou sem valor, e o TypeScript
  estrito obriga a tratar cada caso.
- **Testar:** sem sessão, `/tickets` leva a `/login?redirect=/tickets`, e `/cadastro` abre; com sessão, `/tickets` abre; um
  endereço desconhecido leva a `/tickets` e, sem sessão, de lá ao login; entrar com o `redirect` de `/tickets?pagina=2` volta a
  ela; com `https://exemplo.com` ou `//exemplo.com`, vai a `/tickets`; depois de sair, abrir `/tickets` leva ao login.
- **Não faz parte:** a guarda por perfil do `/painel`, que nasce com a tela, na Entrega 7, e tirar do `/login` quem já entrou,
  que os requisitos não pedem.
- **Pronto quando:** numa janela anônima, `http://localhost:5173/tickets` leva ao login e, depois de entrar, de volta a
  `/tickets`.
- **Commit:** `feat(acesso): exige login nas telas e volta à tela pedida`

### 6.9 Voltar ao login quando o token vence

- **Fazer:** no cliente Axios, o interceptor de resposta. O 401 de uma requisição que levou o token apaga a sessão e leva a
  `/login?redirect=`, com a tela atual (D59, D60). O erro segue para quem fez a chamada.
- **O 401 do login não é sessão vencida:** é senha errada, e a tela de login mostra a mensagem. Quem abre `/login` com uma sessão
  guardada envia o token também no login, então o interceptor ignora o 401 das rotas de `/api/auth`, e não só o das requisições
  sem token.
- **Store fora de componente:** pegue a store da sessão dentro do interceptor, na hora da resposta. No topo do arquivo, o Pinia
  ainda não foi instalado.
- **Testar:** com o `adapter` falso, o 401 de uma rota de chamado apaga a sessão e leva ao login com a tela atual no `redirect`;
  o 401 do login não mexe na sessão nem na rota, mesmo com uma sessão guardada; o 403 e o 404 também não.
- **Não faz parte:** refresh token (seção 8 dos requisitos).
- **Pronto quando:** os três casos têm teste. A tela provisória de `/tickets` não chama a API, então a conferência à mão fica para
  a primeira tela que chama, na Entrega 7.
- **Commit:** `feat(acesso): volta ao login quando o token vence`

### 6.10 Fechar a entrega

- Em `web/`, `npm run type-check`, `npm run test:unit -- --run` e `npm run build` sem erro. No back, que não mudou, `dotnet build`
  sem aviso e `dotnet test` verde, com o código de saída conferido.
- Conferir `.claude/rules/front.md`: todo componente com `<script setup lang="ts">`, sem `any` nem `v-html`, nenhum componente
  chamando o Axios, e só a store mexendo no `localStorage`. Rodar as duas buscas de `.claude/rules/comentarios.md`, que incluem
  `web/src`.
- Conferir que o `web/.env.development` só tem o endereço da API (RNF-15) e que o push mostra `back` e `front` verdes (RNF-21).
- Percorrer no navegador, num banco recriado: um cadastro novo, o mesmo e-mail com 409, a entrada dos três perfis, sair, e abrir
  `/tickets?pagina=2` sem sessão e voltar a ele depois de entrar. As duas telas também em 375 px de largura.
- Marcar em `requisitos.md` só o critério atendido por inteiro: no RF-01, o do cadastro que já entra; no RF-02, os três da tela. O
  do token vencido fica para a Entrega 7, que traz a primeira tela que chama a API.
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega do front de acesso`

## Entrega 7, passo a passo

Um commit por passo. As telas seguem `.claude/rules/front.md`. Cada passo só termina com `npm run type-check` e
`npm run test:unit -- --run` verdes, e o teste vem antes do código. Toda tela que busca dados mostra carregando, vazio, erro e
sucesso, e funciona em 375 px de largura (RNF-18): isso é conferido no passo em que ela nasce, e não no fim. Só o 7.1 muda a
API, e é ela que continua validando os dados.

| # | Passo | Status |
|---|---|---|
| 7.1 | Devolver o Id de quem entrou | `PRONTO` |
| 7.2 | Dar estilo às telas de acesso | `PRONTO` |
| 7.3 | Mostrar status, atraso e data | `PRONTO` |
| 7.4 | Listar os chamados | `PRONTO` |
| 7.5 | Paginar a lista | `PRONTO` |
| 7.6 | Filtrar a lista | `PRONTO` |
| 7.7 | Buscar na lista | `PRONTO` |
| 7.8 | Ver o detalhe | `PRONTO` |
| 7.9 | Abrir chamado | `PRONTO` |
| 7.10 | Comentar | `PRONTO` |
| 7.11 | Assumir e mudar o status | `PRONTO` |
| 7.12 | Ver o painel | `PRONTO` |
| 7.13 | Fechar a entrega | `PRONTO` |

### 7.1 Devolver o Id de quem entrou

- **Fazer:** o campo `id` no `AcessoResponse`, preenchido no login e no cadastro (D64), e no tipo de mesmo nome em
  `types/api.ts`. Em `requisitos.md`, o RF-01 e o RF-02 passam a citar o Id, na versão 1.5. O passo vem antes das telas para que
  os testes delas já nasçam com a sessão completa.
- **Testar:** no login e no cadastro, o `id` da resposta é o do usuário gravado no banco.
- **Ajustar:** `EntrarTests` e `CadastrarTests` conferem a lista exata de campos da resposta, que ganha o `id`. No front, o
  `type-check` acusa os sete arquivos de teste que criam um `AcessoResponse`.
- **Não faz parte:** usar o Id numa tela, do 7.11, e mudar o token, que já o leva (D42).
- **Pronto quando:** `dotnet test` também está verde, e, depois de sair e entrar de novo, a sessão no `localStorage` tem o `id`.
  Uma sessão guardada antes deste passo continua sem ele.
- **Commit:** `feat(acesso): devolve o id de quem entrou`

### 7.2 Dar estilo às telas de acesso

- **Fazer:** o arquivo CSS global, importado no `main.ts`, com as cores e os espaços em variáveis e o estilo de título, rótulo,
  campo, botão e mensagem de erro (D66). Login, cadastro e cabeçalho são os primeiros a usá-lo.
- **O `scoped` para no componente:** o estilo dele não alcança o que está dentro de um componente filho, só o elemento raiz. O
  que mais de uma tela usa, como a classe `.erro`, fica no arquivo global.
- **Testar:** à mão, porque o `jsdom` não calcula layout: as duas telas e o cabeçalho em 375 px e em tela larga, com os três
  erros do cadastro ao mesmo tempo. Os testes que já existem passam sem mudar.
- **Não faz parte:** tema escuro, pacote de CSS e as cores do selo, do 7.3.
- **Pronto quando:** em 375 px, nenhuma das duas telas rola para o lado, e toda cor do CSS vem de uma variável.
- **Commit:** `feat(web): dá estilo às telas de acesso`

### 7.3 Mostrar status, atraso e data

- **Fazer:** em `types/api.ts`, os tipos `StatusTicket`, `Prioridade` e `Modulo`, com os nomes da seção 4 dos requisitos; o
  texto de cada valor, num lugar só, como `Em atendimento`, `Crítica` e `Receituário agronômico`; a função que mostra a data no
  horário local, em `pt-BR`, com o `Intl` do navegador; e, em `components/`, o selo, que recebe `status` e `atrasado`. O atraso
  aparece com cor **e** com a palavra (RF-04).
- **O fuso muda o teste:** a mesma data dá uma hora na sua máquina e outra no CI, que roda em UTC. Fixe o `TZ` no `test.env` do
  `vitest.config.ts`.
- **Testar:** o selo mostra o texto certo nos cinco status e a palavra do atraso só quando `atrasado` é verdadeiro (seção 7 dos
  requisitos); uma data em UTC sai no horário do fuso fixado, inclusive quando ele muda o dia.
- **Não faz parte:** calcular o atraso. A API já o manda pronto (RN-02).
- **Pronto quando:** tirar um valor da lista de textos, só para conferir, deixa o `type-check` vermelho.
- **Commit:** `feat(tickets): mostra status, atraso e data do chamado`

### 7.4 Listar os chamados

- **Fazer:** os tipos da lista em `types/api.ts`, a função em `api/`, o composable e a `TicketsView.vue`, reescrita com
  `<script setup lang="ts">` no lugar da provisória. Cada linha tem número, título, status, prioridade, responsável e prazo, e o
  atendente vê também o solicitante (RF-04). A store da sessão passa a dizer se a pessoa é atendente, Agente ou Admin, num lugar
  só. A lista é uma tabela, que vira blocos em tela estreita (D69). É o maior passo da entrega, porque a primeira tela com dados
  traz tudo isso junto.
- **Testar:** as quatro situações da tela, com a mensagem da API no erro; cada dado da linha; um chamado sem responsável, que
  vem `null`; o atraso marcado; e a coluna do solicitante, que Agente e Admin veem e o Cliente não.
- **Ajustar:** o `App.spec.ts` monta a tela de verdade em `/tickets` e passaria a chamar a rede. Ele precisa do `vi.mock` da
  função nova (D61).
- **Não faz parte:** paginação, filtros, busca e o link para o detalhe, dos passos 7.5 a 7.8. Até lá, aparece só a primeira
  página.
- **Conferir o token vencido (RF-02):** entre, apague as últimas letras do token na chave `deskflow.sessao` do `localStorage` e
  recarregue. A lista chama a API, e a pessoa volta a `/login?redirect=/tickets`. Para a API, token vencido e token estragado
  dão o mesmo 401, e os testes do 4.7 já provam as 2 horas. Marque o critério em `requisitos.md` neste commit.
- **Pronto quando:** com o banco recriado, Bruno vê só os chamados dele e Ana vê todos, também em 375 px.
- **Commit:** `feat(tickets): lista os chamados na tela`

### 7.5 Paginar a lista

- **Fazer:** em `components/`, a paginação, com a página atual, o total de páginas e os botões Anterior e Próxima. A página fica
  na URL, e uma página inválida conta como 1 (D65). Além da última, a tela vai para a última, que vem em `totalPaginas` (D27),
  com `router.replace`: com `push`, o Voltar do navegador cairia de novo na página que não existe.
- **Mudar só a query não monta a tela de novo:** o `onMounted` não roda outra vez, e o `watch` não roda na montagem sem
  `immediate`. Quem usa só um dos dois perde a primeira carga ou as seguintes.
- **Recarregar quando a pessoa muda:** se outra pessoa entra em outra aba, a lista busca os dados de novo, e a da pessoa anterior
  não fica na tela enquanto isso (D70). Quem saiu não conta como outra pessoa: sem sessão, o `App.vue` já leva ao login, e a
  lista não chama a API.
- **Testar os limites** (seção 7 dos requisitos): na primeira página, Anterior fica desabilitado; na última, Próxima; com uma
  página só ou nenhuma, os dois.
- **Testar a tela:** Próxima muda a URL e pede a página 2; abrir `/tickets?pagina=2` já pede a 2; `?pagina=abc`, `0` e o
  parâmetro repetido pedem a 1; `?pagina=99` termina na última; e sem nenhum chamado, quando `totalPaginas` é 0, a tela mostra o
  vazio, em vez de pedir a página 0.
- **Testar a troca de pessoa:** a sessão de outra pessoa faz a lista ser pedida de novo e trocar; sair não a pede.
- **Não faz parte:** escolher o tamanho da página. A tela usa o padrão da API, 20.
- **Pronto quando:** o Voltar do navegador retorna à página anterior da lista. Os 14 chamados de exemplo cabem numa página: abra
  mais sete pelo arquivo `.http` para conferir.
- **Commit:** `feat(tickets): pagina a lista de chamados`

### 7.6 Filtrar a lista

- **Fazer:** os filtros por status, prioridade, módulo e "Somente atrasados" (RF-04), cada um com rótulo e com uma opção sem
  filtro. Eles valem assim que mudam, ficam na URL com os nomes da API, e valor desconhecido conta como sem filtro (D65). Mudar
  um filtro tira a página da URL, e a lista volta à 1.
- **A resposta atrasada:** com dois filtros mudados em seguida, a resposta do primeiro pode chegar depois da do segundo e pôr na
  tela uma lista que não corresponde aos campos. Só a última chamada pode mudar a tela.
- **Testar:** cada filtro vai à API com o nome certo, e vários juntos também; mudar um filtro na página 3 pede a 1; mudar de
  página mantém os filtros; abrir a URL com filtros preenche os campos; `?status=abc` não chega à API; e, com as respostas fora
  de ordem, fica a da última chamada.
- **Não faz parte:** a busca, do 7.7, e mais de um valor por filtro (D35).
- **Pronto quando:** recarregar a página mantém os filtros e a lista.
- **Commit:** `feat(tickets): filtra a lista de chamados`

### 7.7 Buscar na lista

- **Fazer:** o campo de busca, com rótulo, num formulário com o botão Buscar (D68). O texto vai para a URL em `busca`, mantém os
  outros filtros e volta à página 1. Com o campo vazio, o parâmetro sai da URL.
- **O 400 da lista também é de campo:** nele, o `lerErroDeFormulario` devolve a mensagem vazia e o erro em
  `errosPorCampo.busca`. A tela o mostra ao lado do campo, e não numa mensagem de erro em branco.
- **Testar:** digitar não chama a API; enviar chama, com a busca, os filtros e a página 1; abrir a URL com `busca` preenche o
  campo; com 121 caracteres, a mensagem da API aparece ao lado dele.
- **Não faz parte:** destacar o texto achado e limitar o tamanho no front.
- **Pronto quando:** buscar um trecho que só existe na descrição acha o chamado, e o Voltar do navegador devolve ao campo o
  texto da busca anterior.
- **Commit:** `feat(tickets): busca na lista de chamados`

### 7.8 Ver o detalhe

- **Fazer:** a tela `/tickets/:id` (RF-05), com todos os campos do `TicketResponse`, inclusive a data de abertura e a da
  resolução, quando houver, e os comentários na ordem em que a API manda, com autor e data. Na lista, cada chamado ganha o link
  para ela. A rota só aceita número: `/tickets/abc` é um endereço desconhecido e leva a `/tickets`.
- **Um 404 pode vir sem `detail`:** com um número que não cabe num `int`, como em `/tickets/99999999999`, a API nem chega ao
  chamado, e o `lerErroDeFormulario` diria que o servidor não respondeu. Todo 404 desta tela quer dizer que o chamado não foi
  encontrado.
- **O HTML junta as linhas:** sem `white-space: pre-wrap`, a descrição e os comentários perdem as quebras. Uma palavra muito
  longa também alarga a tela em 375 px, se nada a quebrar.
- **Testar:** as quatro situações, em que o vazio é o chamado sem comentários; com e sem data de resolução e responsável; o 404
  com e sem `detail`; `/tickets/abc`; e o link da lista.
- **Não faz parte:** comentar, do 7.10, e as ações, do 7.11.
- **Pronto quando:** Bruno abre um chamado de outra pessoa pelo endereço e vê que ele não foi encontrado, com o mesmo texto de
  um número que não existe (RN-07). O Voltar do navegador leva à lista com os mesmos filtros.
- **Commit:** `feat(tickets): mostra o detalhe do chamado na tela`

### 7.9 Abrir chamado

- **Fazer:** a tela `/tickets/novo` (RF-03), com título, descrição, módulo e prioridade, cada um com rótulo, e o link para ela
  na lista. As opções usam os textos do 7.3. Sucesso leva a `/tickets/:id`, com o `id` que veio no 201. O 400 mostra cada
  mensagem ao lado do seu campo.
- **Opção não escolhida vai como `null`:** um texto vazio não é prioridade nem módulo. A API falharia ao ler o JSON, com a chave
  `$.prioridade` e sem os erros dos outros campos. Com `null`, a chave é `prioridade`, e os quatro erros vêm juntos.
- **Dois cliques, dois chamados:** enquanto a API não responde, o botão fica desabilitado.
- **Testar:** o sucesso leva ao detalhe do número devolvido; o formulário vazio mostra os quatro erros, cada um no seu campo, e
  manda `null` nas duas opções; um segundo envio antes da resposta não chama a API de novo; e, sem resposta da API, a mensagem
  aparece e o que foi digitado continua nos campos.
- **Não faz parte:** validação no front e anexos (seção 8 dos requisitos).
- **Pronto quando:** Bruno abre um chamado, cai no detalhe dele e o encontra na lista.
- **Commit:** `feat(tickets): abre chamado pela tela`

### 7.10 Comentar

- **Fazer:** no detalhe, o formulário de comentário, com rótulo (RF-08). O comentário que veio no 201 entra no fim da lista, sem
  recarregar a página, e o campo fica vazio. Em chamado Fechado, o formulário não aparece (RN-06).
- **Testar:** o comentário novo aparece com o autor, o texto e a data da resposta; o 400 aparece ao lado do campo; o 422, de um
  chamado fechado por outra pessoa enquanto a tela estava aberta, mostra a mensagem da API; em caso de erro, o texto continua no
  campo; um segundo envio antes da resposta não repete o comentário; e Fechado não mostra o formulário, mas Resolvido mostra.
- **Não faz parte:** editar e apagar, que a RN-06 proíbe, e mostrar sozinho o comentário de outra pessoa, porque notificação em
  tempo real está fora do escopo.
- **Pronto quando:** Bruno e Ana comentam no mesmo chamado, e, ao recarregar, a ordem é a mesma.
- **Commit:** `feat(tickets): comenta na tela do chamado`

### 7.11 Assumir e mudar o status

- **Fazer:** em `components/`, as ações do chamado, só para atendente e só as da tabela do RF-07 no status atual. "Assumir para
  mim" aparece quando o Id do responsável não é o da sessão (D64). Assumir usa a rota própria, e as outras mudam o status:
  Retomar atendimento e Reabrir pedem o mesmo, `EmAtendimento`. O 204 não tem corpo, então a tela busca o detalhe de novo.
- **O 422 quer dizer que a tela estava velha:** outra pessoa mudou o chamado antes. Mostre a mensagem da API e busque o detalhe
  também nesse caso, ou as ações continuariam sendo as do status antigo.
- **Buscar de novo sem voltar ao carregando:** trocar a tela inteira desmontaria o formulário, e um comentário começado se
  perderia.
- **Testar as ações** (seção 7 dos requisitos): a lista exata em cada um dos cinco status; em atendimento e aguardando, com o
  responsável igual e com outro de mesmo nome; e o cliente, que não vê nenhuma.
- **Testar a tela:** cada ação chama a função certa, com o status certo; o sucesso mostra o status e o responsável novos; o 422
  mostra a mensagem e atualiza as ações; e um segundo clique antes da resposta não chama a API de novo.
- **Não faz parte:** pedir confirmação antes de fechar, que os requisitos não pedem, e o 409 de duas mudanças ao mesmo tempo, da
  Entrega 10.
- **Pronto quando:** Ana assume, aguarda o cliente, retoma, resolve, reabre, resolve e fecha um chamado só pela tela, e Carla
  assume para si um que era da Ana.
- **Commit:** `feat(tickets): assume e muda o status pela tela`

### 7.12 Ver o painel

- **Fazer:** a tela `/painel` (RF-09), com a quantidade de cada um dos cinco status, na ordem da API e com os textos do 7.3, e o
  total de atrasados. A rota é marcada como só de atendente, e a guarda global leva o Cliente a `/tickets` (D67). O cabeçalho
  ganha o menu, com Chamados para todos e Painel só para atendente.
- **Primeiro a sessão, depois o perfil:** sem sessão, `/painel` leva a `/login?redirect=/painel`. Se quem entrar for Cliente, a
  mesma guarda o leva de lá a `/tickets`.
- **Testar a guarda e o menu:** Agente e Admin abrem a tela e veem o item; o Cliente vai a `/tickets` e não o vê; sem sessão, a
  tela leva ao login; e um Cliente que entra com o `redirect` de `/painel` termina em `/tickets`.
- **Testar a tela:** carregando, erro com a mensagem da API e sucesso, com os cinco status e os atrasados. O vazio aqui é o zero
  em cada número, e não uma mensagem no lugar deles.
- **Não faz parte:** gráfico, link do número para a lista filtrada e o Dapper, da Entrega 8.
- **Pronto quando:** cada número é a quantidade de chamados da lista com o mesmo filtro, e o cabeçalho, com o menu, cabe em 375
  px.
- **Commit:** `feat(painel): mostra o painel aos atendentes`

### 7.13 Fechar a entrega

- Em `web/`, `npm run type-check`, `npm run test:unit -- --run` e `npm run build` sem erro. No back, que mudou no 7.1,
  `dotnet build` sem aviso e `dotnet test` verde, com o código de saída conferido.
- Conferir `.claude/rules/front.md`: todo componente com `<script setup lang="ts">`, sem `any` nem `v-html`, nenhum componente
  chamando o Axios, nenhum enum cru na tela, e os tipos de `types/api.ts` iguais aos DTOs. Rodar as duas buscas de
  `.claude/rules/comentarios.md`.
- Conferir o RNF-18 tela por tela, nas seis: as quatro situações das que buscam dados, com a API parada para o erro; todo campo
  com rótulo; e 375 px de largura.
- Percorrer no navegador, num banco recriado: Bruno abre um chamado, Ana assume e pede uma resposta, Bruno comenta, Ana resolve
  e fecha, e o campo de comentário some. Depois, filtros com busca e página, o chamado alheio, o Bruno em `/painel` e o token
  estragado numa lista filtrada, que volta com os filtros depois do login.
- Marcar em `requisitos.md` só o critério atendido por inteiro: os que faltam do RF-03, do RF-04, do RF-05, do RF-07 e do RF-08,
  e os dois primeiros do RF-09. O terceiro, da consulta agregada, cita o RNF-06 e fica para o Dapper, na Entrega 8.
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega das telas do front`

## Entrega 8, passo a passo

Um commit por passo. Os passos do back só terminam com `dotnet build` sem aviso e `dotnet test` verde, e o teste vem antes do
código. A entrega não muda a resposta do painel (D34), o `PainelService` (D47), a tela nem o esquema do banco: os testes do painel
que já existem são os que provam a troca (D33).

| # | Passo | Status |
|---|---|---|
| 8.1 | Provar o cancelamento do painel | `PRONTO` |
| 8.2 | Consultar o painel com o Dapper | `PRONTO` |
| 8.3 | Resumir o projeto no `CLAUDE.md` | `PRONTO` |
| 8.4 | Fechar a entrega | `PRONTO` |

### 8.1 Provar o cancelamento do painel

- **Fazer:** só um teste, contra a consulta de hoje, com EF Core, para o suporte a cancelamento do RNF-06. Ele protege a troca do
  8.2, como os outros testes do painel.
- **Testar:** com um token já cancelado, a `IPainelConsulta` lança `OperationCanceledException` e não devolve números.
- **Peça a consulta ao contêiner:** crie um escopo no `Services` da `ApiDeTeste` e tire dele a `IPainelConsulta`, que é registrada
  como `Scoped`. Com `new PainelConsulta(...)`, o teste mudaria no 8.2, junto com o construtor (D72).
- **`TaskCanceledException` também vale:** ela herda de `OperationCanceledException`, e o `Assert.ThrowsAsync` só aceita o tipo
  exato. O `ThrowsAnyAsync` aceita os dois.
- **Não faz parte:** mudança em `src/`, e cancelar no meio da consulta, que dependeria de tempo.
- **Pronto quando:** tirar o `cancellationToken` do `ToListAsync`, só para conferir, deixa o teste vermelho.
- **Commit:** `test(painel): prova que a consulta do painel aceita cancelamento`

### 8.2 Consultar o painel com o Dapper

- **Fazer:** o pacote `Dapper`, só na `Infrastructure` (RNF-01), e a `PainelConsulta` reescrita com ele, atrás da mesma
  `IPainelConsulta` (RNF-06, D33). Ela abre a própria `SqlConnection`, com a connection string `Default` do `IConfiguration`, e a
  descarta com `await using` (D72). Os números continuam saindo de um comando só, agrupado por status, com os atrasados contados
  dentro de cada grupo. A condição do atraso vai no SQL, com o momento do `TimeProvider` e os status como parâmetros, e o
  comentário do `Ticket.AtrasadosEm` passa a citar o SQL do painel (D74). O SQL é um texto fixo, sem interpolação (RNF-07). O
  `IConfiguration` já chega à `Infrastructure` pelos pacotes que ela tem, e o registro no `Program.cs` não muda.
- **O Dapper manda o enum como número:** a coluna `Status` guarda o nome, como `Resolvido`, e o parâmetro `StatusTicket.Resolvido`
  chegaria como o número dele. O SQL Server tentaria converter a coluna em número e falharia ao rodar. Mande o nome.
- **Só o `CommandDefinition` leva o token:** a sobrecarga do `QueryAsync` com o SQL e os parâmetros não recebe o
  `CancellationToken`. O teste do 8.1 só acusa a falta dele se o Dapper abrir a conexão: aberta à mão com o token, ela falha antes
  do comando, e o teste passa do mesmo jeito.
- **Testar:** nenhum teste novo. Os do painel passam sem mudar nenhuma conferência: zero nos cinco status, cada quantidade, os
  atrasados com o instante exato e o resolvido depois do prazo, e o cancelamento do 8.1. Os do 403 e do 500, que usam a
  `PainelQuebrado`, também.
- **Ajustar:** o teste `O_painel_usa_um_comando_so` sai (D73). Ele conta pelo interceptor do EF Core, que não vê o Dapper, e
  ficaria vermelho sem defeito.
- **Não faz parte:** o Dapper em outra consulta, mudança na resposta ou na tela, e migration ou índice novo.
- **Pronto quando:** a `PainelConsulta` não cita o `AppDbContext` nem o EF Core, nenhum arquivo fora da `Infrastructure` usa o
  Dapper, e, num banco recriado, cada número do painel bate com a lista filtrada pelo mesmo status, e o de atrasados, com "Somente
  atrasados".
- **Commit:** `refactor(painel): consulta o painel com o dapper`

### 8.3 Resumir o projeto no `CLAUDE.md`

- **Fazer:** o `CLAUDE.md` com comandos, arquitetura e convenções (RNF-24), em no máximo 107 linhas (D75). A arquitetura entra numa
  tabela curta, com os quatro projetos, o `web/` e o que cada um guarda, e o detalhe continua em `.claude/rules/`. Sai o que
  envelheceu, como "Valem a partir da entrega que cria cada parte", e o que repete outro arquivo.
- **Nenhuma regra nova:** o que entrar já está nos requisitos, nas decisões ou em `.claude/rules/`. Uma regra que só exista no
  `CLAUDE.md` é uma decisão sem registro.
- **Testar:** à mão, cada comando citado, na raiz e em `web/`, inclusive o dos hooks. O da migration, sem criar nenhuma: troque
  `add <Nome>` por `list`, com os mesmos `-p` e `-s`.
- **Não faz parte:** o `README.md`, da Entrega 9 (RNF-23), e mudar `.claude/rules/`, os hooks, os agentes ou as skills.
- **Pronto quando:** o arquivo tem no máximo 107 linhas, cada comando dele roda, e ele diz em que projeto fica cada tipo de classe
  sem que seja preciso abrir `.claude/rules/`.
- **Commit:** `docs: resume no CLAUDE.md os comandos, a arquitetura e as convenções`

### 8.4 Fechar a entrega

- `dotnet build` sem aviso e `dotnet test` verde, com o código de saída conferido. O front não mudou: basta o push mostrar os jobs
  `back` e `front` verdes (RNF-21).
- Conferir as camadas com a skill `revisar-camadas`: o Dapper só na `Infrastructure` e só na `PainelConsulta` (RNF-01, RNF-06), o
  SQL com parâmetros (RNF-07), nenhum `DateTime.Now` (RNF-03) e nenhuma migration nova.
- Conferir que o token vai no `CommandDefinition` (RNF-06), que o teste do 8.1 não prova sozinho.
- Percorrer, num banco recriado, o painel pelo Scalar e pela tela, com Ana, e o 403 de Bruno na API.
- Marcar em `requisitos.md` o terceiro critério do RF-09, da consulta agregada.
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega do dapper e da documentação`

## Entrega 9, passo a passo

Um commit por passo. No fim, quem clona o projeto preenche o `.env`, roda `docker compose up --build` e entra no sistema (D9). O
Compose é uma demonstração local: a API roda em `Development` (D76), e as portas ficam só em `127.0.0.1`. O único código que muda é o
do `/health`. Nenhum segredo entra num arquivo versionado nem numa imagem (RNF-15).

| # | Passo | Status |
|---|---|---|
| 9.1 | Responder no `/health` | `PRONTO` |
| 9.2 | Saber quando o banco está pronto | `PRONTO` |
| 9.3 | Subir a API no Compose | `PRONTO` |
| 9.4 | Subir o front no Compose | `PRONTO` |
| 9.5 | Escrever o `README.md` | `PRONTO` |
| 9.6 | Fechar a entrega | `PRONTO` |

### 9.1 Responder no `/health`

- **Fazer:** o `/health` com os health checks do ASP.NET Core, `AddHealthChecks` e `MapHealthChecks`, público e sem conferir o banco
  (RNF-19, D78). O pacote já vem no ASP.NET Core. A rota fica fora dos controllers porque quem a atende é o próprio framework.
- **Testar:** sem token, responde 200; com uma connection string que não leva a banco nenhum, também responde 200, o que prova a D78.
  O teste vem antes do código.
- **Público de forma explícita:** hoje a rota abriria sem marcação, porque o login é exigido em cada controller. O `AllowAnonymous`
  mantém o `/health` aberto se um dia a exigência passar a ser global.
- **Não faz parte:** conferir o banco, uma resposta em JSON e o uso do `/health` pelo Compose.
- **Pronto quando:** `dotnet build` sem aviso, `dotnet test` verde e, com `dotnet run`, `http://localhost:5280/health` abre no
  navegador sem login.
- **Commit:** `feat: responde no /health quando a API está no ar`

### 9.2 Saber quando o banco está pronto

- **Fazer:** no serviço `db`, um healthcheck que faz um `SELECT 1` com o `sqlcmd` da imagem, em `/opt/mssql-tools18/bin/sqlcmd`
  (RNF-20, D79). O intervalo, as tentativas e o tempo inicial precisam cobrir a primeira subida, a mais lenta, que cria os bancos do
  sistema no volume.
- **`Started` não é pronto:** com uma senha fraca, o SQL Server fica alguns segundos no ar e só então cai.
- **O `-C` é obrigatório:** o `sqlcmd` 18 cifra a conexão e recusa o certificado local sem ele.
- **`$$`, e não `$`:** com um só, o Compose troca a variável antes de subir, e a senha fica escrita no comando. Com dois, quem a lê é
  o shell do contêiner, o que pede a forma `CMD-SHELL`.
- **Testar:** à mão. `docker compose up -d db` e `docker compose ps` mostram `starting` e depois `healthy`. Com uma senha errada no
  comando, só para conferir, ele termina em `unhealthy`.
- **Não faz parte:** a API no Compose, do 9.3, e mudança no volume ou na porta.
- **Pronto quando:** o `db` chega a `healthy` com o volume que já existe e com um novo, depois de `docker compose down -v`, que apaga
  os dados de desenvolvimento.
- **Commit:** `build: confere no Compose se o banco está pronto`

### 9.3 Subir a API no Compose

- **Fazer:** um `Dockerfile` da API em duas etapas, a imagem do SDK para publicar e a do ASP.NET Core para rodar, as duas na 10.0; um
  `.dockerignore` na raiz; e o serviço `api`, publicado em `127.0.0.1:5280` (D80), em `Development` (D76), que espera o `db` com
  `condition: service_healthy` (D79). O `Jwt__Chave` vem do `.env`, numa variável obrigatória (D81), e o `.env.example` ganha o nome
  dela. O `ConnectionStrings__Default` é montado no Compose com a mesma variável da senha do `db`, para que as duas não divirjam.
- **O contexto do build é a raiz:** a API depende dos outros três projetos e do `Directory.Build.props`. Sem ele na imagem, os
  projetos ficam sem `TargetFramework`, e a compilação falha.
- **O `.dockerignore` protege o build e os segredos:** o `obj/` do Windows tem caminhos que não existem no contêiner, e o `.env` não
  pode entrar no contexto. Ficam de fora também `bin/`, `.git/` e `web/`.
- **Entre contêineres, o servidor é `db`:** `localhost` seria o próprio contêiner da API. A connection string também precisa aceitar o
  certificado local, com `TrustServerCertificate=True`.
- **A porta de dentro é a 8080:** é o padrão da imagem do ASP.NET Core. O `launchSettings.json`, da 5280 e do `Development`, só vale no
  `dotnet run`.
- **Sem a imagem Alpine:** ela vem sem o ICU, e o SqlClient não abre conexão sem ele.
- **O seu `.env` muda antes do Compose:** sem a chave nova, com pelo menos 32 caracteres, até `docker compose up -d db` para com erro
  (D81).
- **A senha do volume é a da primeira subida:** trocar só a do `.env` deixa o `db` em `unhealthy`, e a API não sobe. Uma senha com `;`
  também quebra a connection string.
- **Testar:** à mão, num volume novo: `docker compose up --build` sobe a API só depois de o `db` ficar `healthy`, o `/health` responde
  200, e Ana entra pelo Scalar e lista os 14 chamados. Subir de novo não repete os exemplos. Sem a chave no `.env`, o Compose para com
  a mensagem.
- **Não faz parte:** o front, do 9.4, mudança em `src/` além do `Dockerfile`, se ele ficar lá, e a imagem no CI: o RNF-21 pede só
  compilar e testar.
- **Pronto quando:** num volume novo, um só `docker compose up --build` deixa a API respondendo, sem reiniciar nada à mão, e
  `docker compose config --no-interpolate` não mostra nenhum valor de segredo.
- **Commit:** `build: sobe a API no Compose depois do banco`

### 9.4 Subir o front no Compose

- **Fazer:** um `web/Dockerfile` em duas etapas, o Node 24 (D62) com `npm ci` e `npm run build`, e o nginx para servir o `dist/` (D77);
  a configuração do nginx; um `web/.dockerignore`, com `node_modules/` e `dist/`; e o serviço `web`, publicado em `127.0.0.1:5173`
  (D80), com o `VITE_API_URL` como argumento do build.
- **O endereço é o do navegador:** quem chama a API é o navegador, na sua máquina, e não o contêiner. Por isso é
  `http://localhost:5280`, e não `http://api:8080`.
- **O argumento precisa existir antes do build:** o Vite grava o valor nos arquivos. Definido só ao rodar o contêiner, ele não faz
  nada. Sem ele, o build passa do mesmo jeito, e o front chama a si mesmo: o login recebe um erro do nginx.
- **As rotas são do Vue Router:** sem mandar o caminho desconhecido para o `index.html`, com `try_files`, abrir ou recarregar
  `/tickets/1` dá o 404 do nginx.
- **Use `localhost` no navegador:** para o CORS, `http://127.0.0.1:5173` é outra origem, e a API não a libera.
- **Feche o `npm run dev` e o `dotnet run` antes:** as portas são as mesmas (D80).
- **Testar:** à mão, em `http://localhost:5173`: Ana entra, vê a lista e o painel; recarregar `/tickets/1` continua no chamado; um
  endereço desconhecido leva a `/tickets`; e Bruno não vê o Painel no menu.
- **Não faz parte:** proxy de `/api` (D77), HTTPS, mudança em `web/src` e a imagem no CI.
- **Pronto quando:** num volume novo, `docker compose up --build` sobe banco, API e front, e o login funciona pela tela (RNF-20).
- **Commit:** `build(web): sobe o front no Compose`

### 9.5 Escrever o `README.md`

- **Fazer:** o `README.md` na raiz (RNF-23), com cinco partes: o cenário, da seção 1 dos requisitos; o que o sistema faz, por perfil;
  imagens das telas, com os chamados de exemplo; como rodar; e as decisões de arquitetura, em poucas linhas, com link para
  [decisoes.md](decisoes.md).
- **Como rodar:** o que precisa estar instalado, copiar o `.env.example` para `.env` e preencher, `docker compose up --build`, os
  endereços do front e do Scalar e os três usuários de exemplo com a senha pública (D45). Diga as exigências dos dois valores: a
  senha, pelo menos 8 caracteres e três tipos entre maiúscula, minúscula, número e símbolo, como pede o SQL Server, e a chave, pelo
  menos 32 caracteres. Depois, como rodar sem o Compose e os testes.
- **Diga o limite:** o Compose é só para a máquina local (D76).
- **Nenhuma decisão nova:** o texto resume o que já está registrado, e o que ainda não existe, como a Entrega 10, não aparece como
  pronto.
- **Testar:** seguir só o `README.md`, num clone novo em outra pasta, com o Compose do projeto parado, porque as portas são as mesmas.
  O nome da pasta dá nome ao volume: com outro nome, o banco nasce vazio.
- **Não faz parte:** hospedagem na nuvem, e mudar o `web/README.md`, que é só do front.
- **Pronto quando:** as cinco partes estão lá, as imagens e os links abrem no GitHub, e o clone novo chega à lista de chamados sem
  nenhum passo que o texto não diga.
- **Commit:** `docs: apresenta o projeto no README`

### 9.6 Fechar a entrega

- `dotnet build` sem aviso e `dotnet test` verde, com o código de saída conferido. Em `web/`, `npm run type-check` e
  `npm run test:unit -- --run`. O push mostra os jobs `back` e `front` verdes (RNF-21).
- Percorrer, num volume novo, `docker compose up --build`: o `/health` com 200 (RNF-19), a API só depois do `db` em `healthy` e a
  entrada dos três perfis pela tela (RNF-20).
- Conferir que nenhum segredo está no `docker-compose.yml`, nos `Dockerfile`, no `.env.example` nem no `README.md`, e que o
  `git status` não mostra o `.env` (RNF-15). A senha pública dos exemplos não conta (D45).
- Conferir que as três portas do Compose estão só em `127.0.0.1` (D76).
- Conferir que o `README.md`, o `web/README.md` e os comandos do `CLAUDE.md` continuam verdadeiros, com o `CLAUDE.md` em no máximo 107
  linhas (D75).
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega da publicação`

## Entrega 10, passo a passo

Um commit por passo. Os passos do back só terminam com `dotnet build` sem aviso e `dotnet test` verde; os do front, com
`npm run type-check` e `npm run test:unit -- --run`. O teste vem antes do código. São três partes independentes: a concorrência
(RNF-10), nos passos 10.1 e 10.2; a gestão de perfis (RF-11), do 10.3 ao 10.7; e a troca de pessoa em outra aba (RN-07, RF-09), no
10.8 e no 10.9. A tela de usuários já nasce com esse cuidado, no 10.6.

| # | Passo | Status |
|---|---|---|
| 10.1 | Recusar a mudança simultânea no chamado | `PRONTO` |
| 10.2 | Tratar o 409 na tela do chamado | `PRONTO` |
| 10.3 | Alterar o perfil no domínio | `PRONTO` |
| 10.4 | Listar os usuários na API | `PRONTO` |
| 10.5 | Alterar o perfil na API | `PRONTO` |
| 10.6 | Ver os usuários na tela | `PRONTO` |
| 10.7 | Alterar o perfil na tela | `PRONTO` |
| 10.8 | Recarregar o detalhe quando a pessoa muda | `PRONTO` |
| 10.9 | Atualizar o painel quando a pessoa muda | `PRONTO` |
| 10.10 | Fechar a entrega | `PRONTO` |

### 10.1 Recusar a mudança simultânea no chamado

- **Fazer:** a coluna `rowversion` do chamado, declarada só na `TicketConfiguration`, como *shadow property* (D82, D37), com a migration
  `AdicionaVersaoNoTicket`; e o `DbUpdateConcurrencyException` no `GlobalExceptionHandler`, com 409 e uma mensagem própria, que diga que
  outra pessoa alterou o chamado (RNF-10). A mensagem da exceção é do EF Core, em inglês, e não pode sair na resposta.
- **Quem muda a versão é o SQL Server**, a cada `UPDATE` na linha. O EF Core só acrescenta a versão lida ao `WHERE`, e a exceção nasce
  quando nenhuma linha é alterada. O `TicketService` não muda.
- **Testar no banco:** dois contextos leem o mesmo chamado e os dois o alteram. O segundo `SaveChangesAsync` lança a exceção, e a mudança
  do primeiro fica.
- **Testar na API, sem depender de tempo:** duas requisições em paralelo passariam ou falhariam por sorte. Um interceptor de teste, que
  altera o chamado por outro contexto logo antes de a API gravar, provoca o conflito sempre. Assumir e mudar o status devolvem 409, com
  `detail` em português.
- **Testar a resolução recusada:** o 409 ao resolver não registra o convite da pesquisa, porque o evento só é tratado depois de salvar
  (RF-10).
- **Testar o comentário:** com o chamado alterado do mesmo jeito, comentar continua com 201 (D83).
- **Não faz parte:** a versão na resposta ou na requisição (D82), `rowversion` no usuário, e tentar de novo sozinho.
- **Pronto quando:** tirar o `IsRowVersion`, só para conferir, deixa os testes do 409 vermelhos, e a migration, lida com
  `dotnet ef migrations script --idempotent`, só acrescenta a coluna.
- **Commit:** `feat(tickets): recusa com 409 a mudança simultânea no chamado`

### 10.2 Tratar o 409 na tela do chamado

- **Fazer:** no `useDetalheDoTicket`, o 409 de uma ação passa pelo mesmo caminho do 422: mostra a mensagem da API e busca o chamado de
  novo (D84). Quem reconhece o status fica em `api/erros.ts`, como o `ehRegraViolada`.
- **Testar:** com 409 ao assumir e ao mudar o status, a mensagem aparece, o chamado é buscado de novo, as ações passam a ser as do status
  novo, e o comentário começado continua no campo. Os outros erros continuam sem nova busca.
- **Não faz parte:** repetir a ação sozinha e o 409 do cadastro, que já mostra a sua mensagem.
- **Pronto quando:** os testes do 422 passam sem mudar.
- **Commit:** `feat(web): atualiza o chamado quando outra pessoa o alterou`

### 10.3 Alterar o perfil no domínio

- **Fazer:** um método do `Usuario` que troca o perfil e recebe também o Id de quem altera. Se for a própria pessoa, lança
  `DomainException`, que já vira 422 (RN-09, RNF-02). E o `Perfil.EhAdmin()`, ao lado do `EhAtendente()`, para que exista uma definição só.
- **A ordem importa:** alterar o próprio é recusado mesmo com o perfil igual. Só depois disso o perfil igual passa sem mudar nada (D88).
- **Testar:** as trocas entre os três perfis; o próprio, com perfil diferente e igual; o mesmo perfil em outra pessoa; e um número fora do
  enum, recusado como no `Usuario.Criar`. O `EhAdmin` com os três perfis.
- **Não faz parte:** conferir se quem altera é Admin, que é do caso de uso, no 10.5.
- **Pronto quando:** o perfil só muda por esse método, e o `Domain` continua sem pacote (RNF-01).
- **Commit:** `feat(usuarios): impede que a pessoa altere o próprio perfil`

### 10.4 Listar os usuários na API

- **Fazer:** `GET /api/usuarios`, com a policy de Admin na rota e a conferência repetida no caso de uso, como já é com o atendente (RF-11).
  A resposta é uma lista com Id, nome, e-mail e perfil, por nome, com o Id no desempate (D86). O Id vai junto porque a rota do 10.5
  precisa dele.
- **O hash não sai do banco** (RNF-08, RNF-13): a consulta traz só as colunas usadas, sem rastrear.
- **O `Email` tem conversão:** peça a propriedade inteira na consulta. Um filtro ou uma ordem por `Email.Valor` não vira SQL.
- **Testar:** Admin recebe todos, na ordem; Agente e Cliente recebem 403; sem token, 401. O caso de uso também recusa sem a policy. O SQL
  da lista não cita o `SenhaHash`.
- **Não faz parte:** paginação, busca e filtro (D86).
- **Pronto quando:** pelo Scalar, Carla vê os três usuários de exemplo, e Ana recebe 403.
- **Commit:** `feat(usuarios): lista os usuários para o admin`

### 10.5 Alterar o perfil na API

- **Fazer:** `PATCH /api/usuarios/{id}/perfil`, só de Admin, que responde 204 (RF-11). O caso de uso confere o perfil do token, depois lê
  no banco se quem pede ainda é Admin (D85), busca a pessoa e chama o método do 10.3. Com o código, a RN-09 e o RF-11 passam a citar a
  conferência no banco.
- **O Id de quem altera vem do token**, nunca do corpo (RN-07). O perfil no corpo é obrigatório e segue o conversor de enum (D26).
- **Testar:** 204, com o perfil novo no banco; o mesmo perfil, 204 (D88); o próprio, 422; pessoa inexistente, 404; perfil ausente,
  desconhecido ou numérico, 400; Agente e Cliente, 403; sem token, 401.
- **Testar o Admin rebaixado:** com dois Admins, o primeiro rebaixa o segundo, e o segundo, com o token antigo, recebe 403 ao tentar
  rebaixar o primeiro, que continua Admin.
- **Testar o próximo login:** o token antigo mantém o acesso anterior às outras rotas, e entrar de novo traz o perfil novo (D8).
- **Não faz parte:** derrubar o token de quem mudou de perfil e mexer nos chamados da pessoa (D89).
- **Pronto quando:** pelo Scalar, Carla promove Bruno a Agente, e ele vê o painel depois de entrar de novo.
- **Commit:** `feat(usuarios): permite ao admin alterar o perfil de outra pessoa`

### 10.6 Ver os usuários na tela

- **Fazer:** a tela `/usuarios`, com nome, e-mail e perfil de cada pessoa (RF-11), a função em `api/`, os tipos em `types/api.ts` e o
  composable. O item Usuários aparece no menu só para Admin. A rota é marcada para Admin, e a guarda leva os outros a `/tickets`, como no
  painel (D67).
- **Situações:** carregando, erro e sucesso. A lista nunca vem vazia, porque quem a abre está nela (RNF-18).
- **Os textos dos perfis:** o enum não aparece cru, e o `type-check` acusa o valor que ficar sem texto, como em `textos/chamado.ts`.
- **Se outra pessoa entra em outra aba:** outro Admin recebe a lista buscada de novo, e os demais vão a `/tickets` (D92). Sem sessão, a
  tela não chama a API: ela já está a caminho do login.
- **Testar:** as três situações; o menu e a guarda com os três perfis; sem sessão, o login com volta à tela pedida (RF-02); e a troca de
  pessoa, para outro Admin e para quem não é, com a resposta atrasada descartada.
- **Não faz parte:** alterar o perfil, do 10.7.
- **Pronto quando:** Carla vê a lista, Ana e Bruno não veem o item e vão a `/tickets` pelo endereço, e a tela funciona em 375 px.
- **Commit:** `feat(web): mostra os usuários ao admin`

### 10.7 Alterar o perfil na tela

- **Fazer:** em cada linha, um seletor de perfil e um botão Salvar (D87). A linha de quem entrou mostra só o texto, porque o próprio perfil
  não pode ser alterado (RN-09). Depois do 204, a linha passa a ter o perfil novo, e a tela avisa que ele vale no próximo login da pessoa
  (RF-11).
- **Durante o envio:** o Salvar da linha fica desabilitado até a resposta. No erro, a mensagem da API aparece e o perfil gravado continua
  sendo o anterior.
- **Todo campo tem rótulo** (RNF-18): com um seletor por linha, o rótulo precisa dizer de quem é o perfil.
- **Testar:** mudar o seletor não chama a API; Salvar chama, com o Id e o perfil certos; a própria linha não tem seletor; o sucesso, o erro
  e o botão durante o envio.
- **Não faz parte:** pedir confirmação e alterar várias pessoas de uma vez.
- **Pronto quando:** Carla promove Bruno pela tela, e ele vê o Painel no menu depois de sair e entrar.
- **Commit:** `feat(web): permite ao admin alterar perfis`

### 10.8 Recarregar o detalhe quando a pessoa muda

- **Fazer:** o `useDetalheDoTicket` acompanha, além do número do chamado, o Id de quem está na sessão, como o `useListaDeTickets` já faz, e
  busca o chamado de novo quando ele muda (RN-07, D90).
- **Quem saiu não é outra pessoa:** sem sessão, a tela já está a caminho do login, e a chamada iria sem token.
- **A ação em andamento também conta:** hoje o `executarAcao` só descarta a resposta quando o número muda. Com outra pessoa no mesmo
  chamado, a resposta pedida pela anterior também não pode chegar à tela.
- **Testar:** outra pessoa que pode ver o chamado recebe os dados e as ações dela; um Cliente que não pode vê `Chamado não encontrado.`,
  sem nada do anterior; a resposta atrasada da pessoa anterior é descartada, na carga e na ação; e sair não busca nada.
- **Não faz parte:** guardar o comentário começado pela pessoa anterior (D90).
- **Pronto quando:** com um chamado de Ana aberto numa aba e Bruno entrando em outra, a primeira deixa de mostrá-lo sem recarregar a
  página.
- **Commit:** `fix(web): recarrega o chamado quando outra pessoa entra em outra aba`

### 10.9 Atualizar o painel quando a pessoa muda

- **Fazer:** o `usePainel` acompanha quem está na sessão. Para outro atendente, busca os números de novo; o Cliente vai a `/tickets` (RF-09,
  D91).
- **O `onMounted` roda uma vez só:** a carga passa a depender de um valor que muda, e a resposta antiga pode chegar depois da nova.
- **Testar:** outro atendente recebe os números novos; o Cliente vai a `/tickets`, sem nenhuma chamada ao painel; a resposta atrasada é
  descartada; e sair não busca nada.
- **Não faz parte:** atualizar os números de tempos em tempos.
- **Pronto quando:** com o painel de Ana aberto numa aba e Bruno entrando em outra, a primeira vai aos chamados dele.
- **Commit:** `fix(painel): atualiza o painel quando outra pessoa entra em outra aba`

### 10.10 Fechar a entrega

- `dotnet build` sem aviso e `dotnet test` verde, com o código de saída conferido. Em `web/`, `npm run type-check` e
  `npm run test:unit -- --run`. O push mostra os jobs `back` e `front` verdes (RNF-21).
- Conferir as camadas e o acesso, com a skill `revisar-camadas` e o agente `revisor-de-acesso`: há rotas, consulta e DTO novos.
- Percorrer, num volume novo, `docker compose up --build`: a promoção de Bruno pela tela, o 403 de Ana na API e o 422 de Carla no próprio
  perfil. Com duas abas, trocar de pessoa com o detalhe, com o painel e com
  a tela de usuários abertos.
- Marcar em `requisitos.md` os três critérios do RF-11.
- Atualizar o `README.md`: o Admin deixa de fazer "por enquanto, o mesmo que o Agente". Conferir também o `CLAUDE.md`, em no máximo 107
  linhas (D75).
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega das melhorias`

## Entrega 11, passo a passo

Um commit por passo, só no front. Cada passo termina com `npm run type-check` e `npm run test:unit -- --run`, e com a conferência à mão em
375 px e em tela larga, porque o `jsdom` não calcula layout. O CSS continua próprio (D66), e a direção é a da D93: linhas claras, lista
densa e uma ação principal por tela. A medida de boa prática é a WCAG 2.2, nível AA (RNF-26, D98). A API não muda.

| # | Passo | Status |
|---|---|---|
| 11.1 | Renovar as cores, os botões e os campos | `PRONTO` |
| 11.2 | Identificar o sistema e a tela atual | `PRONTO` |
| 11.3 | Tornar os formulários mais claros | `PRONTO` |
| 11.4 | Dar o novo visual às telas de acesso | `PRONTO` |
| 11.5 | Deixar a lista mais densa | `PRONTO` |
| 11.6 | Limpar filtros e voltar à lista | `PRONTO` |
| 11.7 | Separar a conversa dos dados no detalhe | `PRONTO` |
| 11.8 | Confirmar antes de fechar o chamado | `PRONTO` |
| 11.9 | Ajustar a abertura do chamado e os usuários | `PRONTO` |
| 11.10 | Abrir a lista a partir do painel | `PRONTO` |
| 11.11 | Fechar a entrega | `PRONTO` |

### 11.1 Renovar as cores, os botões e os campos

- **Fazer:** no `main.css`, a nova paleta nas variáveis, o tamanho dos textos, o botão discreto como padrão, uma classe para o principal e
  o foco visível de links, botões e campos (D93). O botão que envia cada formulário recebe a classe do principal, menos Comentar e Buscar.
- **Duas linhas diferentes:** a que só separa blocos pode ser clara. A borda do campo é o que mostra que ali se digita, e precisa de
  contraste de 3 para 1 com o fundo. Uma variável só para as duas não serve.
- **Contraste do texto:** 4,5 para 1, inclusive o secundário, o do botão desabilitado que ainda precisa ser lido e o do selo.
- **Área de clique:** botões, links do menu e a marcação "Somente atrasados" têm pelo menos 24 px de altura e de largura, mesmo na lista densa.
- **O campo continua com 16 px:** abaixo disso, o Safari do iPhone amplia a tela ao focar.
- **Testar:** os testes que existem passam sem mudar. À mão, percorrer cada tela só com o teclado e ver sempre onde está o foco.
- **Não faz parte:** mudar o HTML além das classes, tema escuro (D95) e fonte baixada.
- **Pronto quando:** toda cor do CSS vem de uma variável, e nenhuma tela tem dois botões cheios.
- **Commit:** `feat(web): renova as cores, os botões e os campos`

### 11.2 Identificar o sistema e a tela atual

- **Fazer:** o nome DeskFlow no começo do cabeçalho e o item da tela atual marcado, no menu do topo (D94). Sair vira botão discreto.
- **O detalhe também é Chamados:** `/tickets/1` e `/tickets/novo` são rotas irmãs de `/tickets`, e não filhas. Por isso o
  `router-link-active` do Vue Router não marca o item sozinho.
- **O título da aba:** cada tela tem o seu, como `Chamado 11 | DeskFlow`, definido num lugar só, no router. O número vem do endereço, e não
  da resposta da API.
- **O foco acompanha a troca de tela:** no front, a página não recarrega, e o leitor de tela não percebe que ela mudou. Depois de navegar,
  o foco vai para o `h1`. Mudar só o filtro ou a página da lista não tira o foco de onde está.
- **No detalhe, o `h1` ainda não existe:** ele só aparece quando o chamado chega. Até lá, o foco precisa de outro lugar para ir.
- **Não só pela cor:** o item atual leva também o `aria-current`, para quem usa leitor de tela.
- **Testar:** o item marcado em `/tickets`, no detalhe, em `/tickets/novo`, em `/painel` e em `/usuarios`, e só um por vez. O título de cada
  tela, inclusive ao ir de um chamado para outro, e o foco no `h1` ao navegar, mas não ao filtrar.
- **Não faz parte:** menu lateral (D94) e menu que abre e fecha no celular.
- **Pronto quando:** com os três itens do Admin e um nome comprido, o cabeçalho não rola para o lado em 375 px.
- **Commit:** `feat(web): mostra o sistema e a tela atual no cabeçalho e na aba`

### 11.3 Tornar os formulários mais claros

- **Fazer:** nos formulários de login, cadastro, abertura e comentário, ligar cada erro ao seu campo, com `aria-describedby` e
  `aria-invalid`; levar o foco ao primeiro campo com erro depois do 400; mostrar os limites do título e da senha do cadastro antes do erro
  (D101); e, durante o envio, desabilitar o botão e trocar o texto, como em `Entrando...`.
- **O login e o cadastro ainda aceitam dois cliques:** no cadastro, o segundo envio recebe o 409 do e-mail que o primeiro acabou de
  gravar.
- **O navegador pode preencher a senha:** o `autocomplete` diz o que é cada campo. No login, a senha é `current-password`; no cadastro,
  `new-password`.
- **Espere a tela mudar antes do foco:** o erro só existe no HTML depois do `nextTick`, e o campo desabilitado não recebe foco.
- **Testar:** o erro de cada campo ligado a ele; o foco no primeiro com erro, na ordem da tela; a dica do título e a da senha; um clique
  duplo no login e no cadastro faz uma chamada só; e o botão volta depois do erro.
- **Não faz parte:** validar no front (D101), contador de letras e medidor de força da senha.
- **Pronto quando:** dá para se cadastrar, errar os três campos e corrigi-los só com o teclado.
- **Commit:** `feat(web): liga os erros aos campos e mostra os limites`

### 11.4 Dar o novo visual às telas de acesso

- **Fazer:** login e cadastro num bloco centralizado, com o nome DeskFlow em cima, porque nessas telas não há cabeçalho.
- **Um título só:** o `h1` continua sendo Entrar ou Cadastrar-se, e o nome do sistema não é título.
- **Testar:** os testes das duas telas passam sem mudar. À mão, os três erros do cadastro ao mesmo tempo.
- **Não faz parte:** imagem de fundo, logotipo e recuperar senha.
- **Pronto quando:** em 375 px, o formulário cabe sem rolar para o lado, e o teclado do celular não esconde o campo em uso.
- **Commit:** `feat(acesso): renova as telas de entrada e de cadastro`

### 11.5 Deixar a lista mais densa

- **Fazer:** linhas mais baixas, cabeçalho da tabela discreto, destaque da linha sob o mouse, solicitante e responsável em tom secundário,
  "Abrir chamado" ao lado do título com a aparência do botão principal, e busca e filtros mais compactos.
- **Continua link:** "Abrir chamado" leva a outra tela, e por isso só a aparência é de botão. Assim ele ainda abre em outra aba.
- **Nada some:** os sete dados do RF-04, os rótulos dos filtros (RNF-18) e os blocos da tela estreita (D69) continuam.
- **Testar:** os testes da lista passam sem mudar. À mão, com título e nomes compridos e sem espaço.
- **Não faz parte:** ordenar por coluna, escolher colunas e cor por prioridade: a única cor forte da linha é a do atraso.
- **Pronto quando:** em tela larga, cabem mais chamados à vista do que antes, e em 375 px nada rola para o lado.
- **Commit:** `feat(tickets): deixa a lista de chamados mais densa`

### 11.6 Limpar filtros e voltar à lista

- **Fazer:** um botão Limpar filtros, que tira a busca e os filtros da URL e aparece só quando há algum ativo, também junto de "Nenhum
  chamado encontrado."; e, no detalhe, o link Voltar aos chamados, com os filtros e a página de antes (D100).
- **De onde veio a pessoa:** o Vue Router guarda o endereço anterior no estado do histórico. Só vale se for o da lista. Quem veio do painel,
  de `/tickets/novo` ou de outra aba vai a `/tickets`.
- **Avisar sem interromper:** "Carregando chamados..." e "Nenhum chamado encontrado." levam `role="status"`, para que o leitor de tela os
  leia sem mudar o foco. O `alert` continua só para erro. O elemento com o `role` já precisa estar na tela quando o texto muda.
- **Testar:** limpar volta à página 1 e esvazia os campos; sem filtro, o botão não aparece; o link volta com os filtros e a página, e sem
  eles quando a pessoa chegou por outro caminho.
- **Não faz parte:** guardar filtros no navegador (D100) e filtros salvos por pessoa.
- **Pronto quando:** filtrar, ir à página 2, abrir um chamado e voltar pelo link mostra a mesma lista.
- **Commit:** `feat(tickets): limpa os filtros e volta à lista como ela estava`

### 11.7 Separar a conversa dos dados no detalhe

- **Fazer:** em tela larga, duas colunas: descrição, comentários e o campo de comentar à esquerda; status, ações e dados à direita. Em tela
  estreita, uma coluna, com o status e as ações antes da conversa. A ação principal de cada status é a da D93.
- **A ordem do HTML é a da tela estreita:** o grid do CSS só muda o lugar na tela larga. O teclado e o leitor de tela seguem o HTML.
- **Testar:** em cada status, qual ação é a principal e que só há uma. No Aberto, Assumir; "Assumir para mim" nunca é a principal. Os
  testes das ações, do comentário e da troca de chamado continuam passando.
- **Não faz parte:** mudar quais ações aparecem ou a ordem delas (RF-07) e fixar a coluna ao rolar.
- **Pronto quando:** com dez comentários, as ações ficam à vista ao abrir o chamado, na tela larga e em 375 px.
- **Commit:** `feat(tickets): separa a conversa dos dados no detalhe`

### 11.8 Confirmar antes de fechar o chamado

- **Fazer:** Fechar abre uma janela que diz que o chamado não poderá ser reaberto, com os botões Cancelar e Fechar chamado. Só o segundo
  chama a API (D99).
- **Use o `<dialog>` com `showModal`:** o navegador prende o foco na janela, a fecha com Esc e devolve o foco ao botão. Com o atributo
  `open`, nada disso acontece.
- **O foco começa em Cancelar:** assim, um Enter a mais não fecha o chamado.
- **O `jsdom` pode não ter o `showModal`:** confira antes de escrever o teste. Se faltar, ele precisa de um substituto só no teste.
- **Testar:** Fechar não chama a API; Cancelar e Esc também não; confirmar chama uma vez; as outras ações continuam com um clique; e
  trocar de chamado com a janela aberta não fecha o novo.
- **Não faz parte:** confirmar outras ações e mudar a API.
- **Pronto quando:** dá para fechar e para desistir só com o teclado, no Aberto e no Resolvido.
- **Commit:** `feat(tickets): pede confirmação antes de fechar o chamado`

### 11.9 Ajustar a abertura do chamado e os usuários

- **Fazer:** em `/tickets/novo`, módulo e prioridade lado a lado quando couberem; em `/usuarios`, a mesma tabela da lista de chamados, com
  Salvar discreto em cada linha.
- **O estilo que se repete:** a tabela passa a ter dois usos, e o que for igual sai do `scoped` da lista para o `main.css` (D66).
- **Testar:** os testes das duas telas passam sem mudar. À mão, os quatro erros da abertura ao mesmo tempo, cada um no seu campo.
- **Não faz parte:** campo novo e validação no front.
- **Pronto quando:** as duas telas funcionam em 375 px.
- **Commit:** `feat(web): ajusta a abertura do chamado e a tela de usuários`

### 11.10 Abrir a lista a partir do painel

- **Fazer:** cada número do painel vira um link para a lista já filtrada (D96), com o novo visual. Atrasados continua numa linha só dele.
- **Use os nomes da URL da lista** (D65): `status` com o valor da API e `somenteAtrasados=true`. O texto da tela, como "Em atendimento",
  não serve de filtro.
- **O link precisa dizer aonde leva:** "4", sozinho, não ajuda quem usa leitor de tela.
- **Testar:** o endereço de cada um dos cinco status e o de Atrasados, inclusive com zero.
- **Não faz parte:** gráfico, período e filtro no próprio painel.
- **Pronto quando:** com os chamados de exemplo, a quantidade da lista aberta bate com o número clicado, nos seis.
- **Commit:** `feat(painel): abre a lista filtrada a partir de cada número`

### 11.11 Fechar a entrega

- `npm run type-check`, `npm run test:unit -- --run` e `npm run build`. O push mostra os jobs `back` e `front` verdes (RNF-21).
- Percorrer todas as telas com os três perfis, em 375 px e em tela larga, com o mouse e só com o teclado.
- Conferir com o DevTools do navegador o contraste do texto, dos campos e do selo, e rodar a auditoria de acessibilidade do Lighthouse em
  cada tela. Ela não acha tudo: o teclado e a ordem do foco são conferidos à mão.
- Conferir cada tela com zoom de 200% e em 320 px de largura, o mínimo da WCAG 2.2 AA, menor que os 375 px do RNF-18 (RNF-26).
- Refazer as imagens de `docs/imagens/`, com os chamados de exemplo, e conferir se o `README.md` ainda descreve as telas.
- Marcar em `requisitos.md` os critérios novos do RF-01, RF-03, RF-04, RF-05, RF-07 e RF-09.
- Pedir a revisão da entrega, corrigir o que ela apontar e atualizar o "Estado atual".
- **Commit:** `docs: fecha a entrega do visual`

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
