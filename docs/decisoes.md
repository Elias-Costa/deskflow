# Decisões do DeskFlow

Toda decisão de negócio, arquitetura ou método que precisou ser tomada, **com o porquê**.

Antes de decidir algo novo, procure aqui e nos [requisitos](requisitos.md). Não achou? Descreva as
opções com o custo de cada uma, pergunte ao mantenedor e registre a resposta **antes** de implementar.

| Status | Significado |
|---|---|
| **Decidida** | Respondida pelo mantenedor |
| **Provisória** | Está nos requisitos ou na configuração, mas foi escolhida sem perguntar. Falta confirmar ou trocar |
| **Em aberto** | Identificada e não decidida. Bloqueia o que depende dela |
| **Revogada** | Substituída por outra, que é citada |

## Índice

| ID | Decisão | Status |
|---|---|---|
| D1 | Os requisitos são a referência do projeto | Decidida |
| D2 | O código é escrito pelo mantenedor | Decidida |
| D3 | O agente não escreve no git nem no GitHub | Decidida |
| D4 | .NET 10, Vue 3, SQL Server, EF Core e Dapper | Decidida |
| D5 | `CLAUDE.md`, `.claude/` e `docs/` são versionados e públicos | Decidida |
| D6 | Prazo em horas corridas, mantido na reabertura | Decidida |
| D7 | Respostas da API: 404 para chamado alheio, 201 ao comentar, painel com os cinco status | Decidida |
| D8 | Perfis: cadastro cria Cliente, e o Admin não altera o próprio | Decidida |
| D9 | README com instrução de como rodar | Decidida |
| D10 | Sem repositórios, MediatR nem AutoMapper | Decidida |
| D11 | O tamanho dos textos é validado só na entrada da API | Decidida |
| D12 | O CI começa no fim da Entrega 1, pelo back | Decidida |
| D13 | O Id do usuário é um `Guid` | Decidida |
| D14 | O chamado guarda a data de abertura | Decidida |
| D15 | Cenário de software para o agronegócio, com o módulo no chamado | Decidida |
| D16 | O comentário é guardado sem os espaços das pontas | Decidida |
| D17 | O nome do usuário é guardado sem os espaços das pontas | Decidida |
| D18 | Sem banco, os chamados ficam numa classe própria, em memória | Decidida |
| D19 | O Id do chamado é o número dele, um `int` gerado por quem guarda | Decidida |
| D20 | O usuário fixo da Entrega 2 entra por `IUsuarioAtual` | Decidida |
| D21 | Os testes de integração começam na Entrega 2, ainda sem banco | Decidida |
| D22 | A lista já nasce ordenada e paginada, no formato final | Decidida |
| D23 | As pessoas saem na resposta como objeto com `id` e `nome` | Decidida |
| D24 | O tamanho dos textos é contado sem os espaços das pontas | Decidida |
| D25 | Um `TicketService` com um método por caso de uso | Decidida |
| D26 | A API só aceita enum pelo nome exato, com conversor próprio | Decidida |
| D27 | Página além da última devolve 200 com a lista vazia | Decidida |
| D28 | Corpo maior que o limite do servidor devolve 413 | Decidida |
| D29 | Os usuários de exemplo guardam um marcador no lugar do hash até a Entrega 4 | Decidida |
| D30 | O usuário fixo existe no banco com o mesmo Id, gravado por quem prepara os dados | Decidida |
| D31 | A regra do atraso para o SQL fica no `Ticket`, ao lado de `EstaAtrasado` | Decidida |
| D32 | A busca diferencia acento, com a collation declarada nas colunas | Decidida |
| D33 | O painel nasce com EF Core, já atrás de `IPainelConsulta` | Decidida |
| D34 | O painel responde uma lista por status e o total de atrasados | Decidida |
| D35 | Enum na URL segue a regra do corpo, um valor por filtro | Decidida |
| D36 | Cada teste de integração tem o seu banco | Decidida |
| D37 | A chave do comentário existe só no mapeamento | Decidida |
| D38 | A busca ignora os espaços das pontas | Decidida |
| D39 | A busca aceita até 120 caracteres | Decidida |
| D40 | O hash da senha usa o `PasswordHasher` da Microsoft, com 220 mil iterações | Decidida |
| D41 | O token é criado com o `JsonWebTokens` e validado pelo `JwtBearer` | Decidida |
| D42 | O token leva o Id, o nome e o perfil | Decidida |
| D43 | O cadastro confere o e-mail de novo quando o banco recusa a gravação | Decidida |
| D44 | Até a Entrega 5, o formato do e-mail é conferido com `[EmailAddress]` | Decidida |
| D45 | A senha dos usuários de exemplo é uma constante pública | Decidida |
| D46 | Os testes se autenticam com um token do gerador da própria API | Decidida |
| D47 | O painel ganha um `PainelService`, que confere o perfil | Decidida |
| D48 | A senha vale como foi digitada, com os espaços das pontas | Decidida |
| D49 | O login não iguala o tempo de resposta | Decidida |
| D50 | O formato do e-mail é conferido com o `MailAddress` do .NET | Decidida |
| D51 | O cadastro recusa e-mail inválido com 400, por um atributo que pergunta ao `Email` | Decidida |
| D52 | O limite de 200 do e-mail fica no `Email`, numa constante só | Decidida |
| D53 | O e-mail lido do banco também é conferido | Decidida |
| D54 | `Usuario.Criar` recebe o `Email` já criado | Decidida |
| D55 | O evento é publicado por um interceptor do EF Core | Decidida |
| D56 | O tratador tem uma interface só do `TicketResolvido` | Decidida |
| D57 | Os chamados de exemplo não disparam eventos | Decidida |
| D58 | O front lê o endereço da API de uma variável do Vite | Decidida |
| D59 | A sessão do navegador vale até sair ou até um 401 | Decidida |
| D60 | A tela pedida vai na URL do login | Decidida |
| D61 | Os testes do front usam o Vue Test Utils e o `vi.mock` | Decidida |
| D62 | O CI do front usa o Node 24 | Decidida |
| D63 | Sair numa aba leva as outras ao login | Decidida |
| D64 | O login e o cadastro devolvem também o Id da pessoa | Decidida |
| D65 | Os filtros e a página da lista ficam na URL | Decidida |
| D66 | O front usa CSS próprio, sem biblioteca | Decidida |
| D67 | O cliente que abre o painel vai para os chamados | Decidida |
| D68 | A busca só dispara com Enter ou com o botão | Decidida |
| D69 | Em tela estreita, a tabela de chamados vira blocos | Decidida |
| D70 | A lista recarrega quando outra pessoa entra em outra aba | Decidida |
| D71 | Na tela do chamado, comentar e mudar o status esperam um pelo outro | Decidida |
| D72 | O painel abre a própria conexão para o Dapper | Decidida |
| D73 | Com o Dapper, o teste do painel não conta os comandos | Decidida |
| D74 | A regra do atraso ganha uma cópia no SQL do painel, citada no `Ticket` | Decidida |
| D75 | O `CLAUDE.md` não passa de 107 linhas | Decidida |
| D76 | No Compose, a API roda em `Development` | Decidida |
| D77 | No contêiner, o nginx serve o front, e o endereço da API entra no build | Decidida |
| D78 | O `/health` só diz se a API está no ar | Decidida |
| D79 | Quem espera o banco é o Compose, por um healthcheck | Decidida |
| D80 | O front do Compose responde na porta 5173 | Decidida |
| D81 | Sem a chave do JWT no `.env`, o Compose não sobe | Decidida |
| D82 | O 409 do chamado cobre só requisições simultâneas | Decidida |
| D83 | Comentar não confere a versão do chamado | Decidida |
| D84 | No 409, a tela do chamado mostra a mensagem e busca de novo | Decidida |
| D85 | Ao alterar um perfil, a API confere no banco se quem pede ainda é Admin | Decidida |
| D86 | A lista de usuários vem inteira, por nome | Decidida |
| D87 | O perfil só muda ao clicar em Salvar | Decidida |
| D88 | Pedir o perfil que a pessoa já tem devolve 204 | Decidida |
| D89 | O atendente que vira Cliente continua responsável pelos seus chamados | Decidida |
| D90 | O detalhe do chamado recarrega quando outra pessoa entra em outra aba | Decidida |
| D91 | O painel se atualiza quando outra pessoa entra em outra aba | Decidida |
| D92 | A tela de usuários se atualiza quando outra pessoa entra em outra aba | Decidida |
| D93 | Visual minimalista, com uma ação principal por tela | Decidida |
| D94 | O menu continua no topo | Decidida |
| D95 | Só o tema claro | Decidida |
| D96 | Cada número do painel abre a lista filtrada | Decidida |
| D97 | O visual é a Entrega 11, depois das Melhorias | Decidida |
| D98 | A medida de boa prática nas telas é a WCAG 2.2, nível AA | Decidida |
| D99 | Fechar um chamado pede confirmação | Decidida |
| D100 | Limpar filtros e voltar à lista como ela estava | Decidida |
| D101 | O formulário mostra os limites antes do erro | Decidida |
| D102 | Quem altera o usuário carrega o hash junto | Decidida |
| D103 | A lista e o detalhe recarregam também quando muda só o perfil | Decidida |
| D104 | O nome nas telas de acesso só aparece sem sessão | Decidida |
| D105 | Depois de uma ação ou de um comentário, o foco volta e o resultado é avisado | Decidida |
| D106 | Um ponto de cor ao lado do nome do status | Decidida |

## D1: os requisitos são a referência do projeto

**18/12/2026, decidida.** `requisitos.md` diz o que cada entrega precisa cumprir. Onde outro texto
divergir, ele manda.

**Por quê:** um critério de aceite escrito antes do código diz quando a entrega terminou.

## D2: o código é escrito pelo mantenedor

**26/10/2026, decidida.** O Claude explica, orienta e revisa. Só escreve em `src/`, `tests/` e `web/`
quando a mensagem pedir aquele código.

**Por quê:** quem mantém o sistema precisa entender, justificar e saber refazer cada parte dele.

## D3: o agente não escreve no git nem no GitHub

**18/12/2026, decidida.** Um hook e as regras `deny` barram a escrita, e a leitura é livre. O agente sugere
a mensagem de commit.

**Por quê:** a árvore de trabalho guarda o que ainda não foi commitado, e um checkout ou reset apagaria. O
histórico também precisa ser do autor.

## D4: .NET 10, Vue 3, SQL Server, EF Core e Dapper

**18/12/2026, decidida.** EF Core para a escrita e o dia a dia, Dapper para a leitura agregada do painel.

**Por quê:** são as versões com suporte, e cada ferramenta de dados fica onde rende mais.

## D5: `CLAUDE.md`, `.claude/` e `docs/` são versionados e públicos

**18/12/2026, decidida.**

**Por quê:** as regras que o agente segue fazem parte de como o projeto é construído. Versionadas, valem
em qualquer máquina e mudam junto com o código. Anotação pessoal fica no `CLAUDE.local.md`, ignorado pelo git.

## D6: prazo em horas corridas, mantido na reabertura

**18/12/2026, decidida.** RN-01 e RN-05. Noite e fim de semana contam, e o chamado reaberto mantém o
prazo original, então pode já voltar atrasado.

**Por quê:** é a regra mais simples de explicar e testar. **Descartadas:** horário comercial, que exige
calendário e feriados; pausa enquanto aguarda o cliente, que exige guardar cada parada; e prazo novo na
reabertura, que esconderia o atraso.

## D7: respostas da API

**18/12/2026, decidida.** Chamado alheio responde 404 (RN-07), comentar responde 201 (RF-08), e o
painel devolve os cinco status, com zero quando não houver (RF-09).

**Por quê:** o 404 não revela que o chamado existe; 201 é o código de recurso criado; e com os cinco
status a tela não precisa adivinhar o que faltou. **Descartada:** 403 para chamado alheio, mais claro
para depurar, mas que confirmaria a existência dele.

## D8: perfis

**18/12/2026, decidida.** Quem se cadastra é Cliente; só o Admin muda perfis, e não o próprio (RN-09,
RF-11). O perfil novo vale no próximo login.

**Por quê:** impede que o sistema fique sem Admin, e o perfil dentro do token não custa consulta.

**Custo aceito:** quem perde o perfil de Agente mantém o acesso antigo por até 2 horas, até o token
expirar. Ler o perfil no banco a cada requisição valeria na hora, com uma consulta a mais em todas elas.

A gestão de perfis é bônus e fica para a Entrega 10.

## D9: README com instrução de como rodar

**18/12/2026, decidida.** RNF-23.

**Por quê:** quem avalia o projeto consegue vê-lo funcionando com um comando.

## D10: sem repositórios, MediatR nem AutoMapper

**18/12/2026, decidida.** A `Application` usa `IAppDbContext`, com `DbSet`, e por isso referencia o
pacote do EF Core.

**Por quê:** o `DbContext` já é Repository e Unit of Work, e as versões atuais das duas bibliotecas pedem
chave de licença. **Custo aceito:** a `Application` depende do EF Core. **Descartada:** um
repositório por agregado, que tiraria essa dependência, mas pediria mais uma camada e uma consulta à
parte para a lista paginada.

## D11: o tamanho dos textos é validado só na entrada da API

**18/12/2026, decidida.** O DTO confere os limites (título de 5 a 120, descrição até 4000, comentário até 2000),
e a coluna do banco também tem o máximo (RNF-11). O domínio exige só que o texto não seja vazio.

**Por quê:** a regra fica num lugar só, e o erro sai como 400, ao lado do campo.

**Custo aceito:** o domínio aceita um texto comprido demais vindo de outro caminho, e aí quem recusa é o banco,
com um erro menos claro. **Descartada:** repetir o limite no domínio, que o deixaria em dois lugares.

## D12: o CI começa no fim da Entrega 1, pelo back

**18/12/2026, decidida.** RNF-21. O GitHub Actions compila e roda os testes do back já no fim da Entrega 1. O
front entra no CI na Entrega 6, quando passa a existir.

**Por quê:** cada entrega seguinte é conferida numa máquina limpa, e não só na de quem escreveu.

**Custo aceito:** um arquivo a mais para manter desde cedo, que muda de novo quando o front chegar.
**Descartada:** deixar tudo para a Entrega 9, quando um problema de ambiente só apareceria com oito entregas
prontas.

## D13: o Id do usuário é um `Guid`

**18/12/2026, decidida.** Vale para o solicitante, o responsável, o autor do comentário e o próprio `Usuario`.

**Por quê:** o usuário já nasce com Id, sem depender do banco, e o compilador impede trocar o Id dele pelo
número do chamado.

**Custo aceito:** 16 bytes por chave, um índice que fragmenta mais no SQL Server e um valor ruim de ler ao
depurar. **Descartada:** `int` gerado pelo banco, menor e legível, mas que só existe depois de salvar, é fácil
de adivinhar e se confunde com o número do chamado sem erro de compilação.

## D14: o chamado guarda a data de abertura

**18/12/2026, decidida.** RF-05. A propriedade se chama `AbertoEm`, com o mesmo verbo de `Ticket.Abrir`.

**Por quê:** é um fato do chamado, e o detalhe a mostra. **Custo aceito:** uma coluna a mais, que hoje repete o
que o prazo já permite calcular. **Descartada:** calcular a data como prazo menos SLA, que daria errado nos
chamados antigos se a tabela da RN-01 mudasse.

## D15: cenário de software para o agronegócio, com o módulo no chamado

**18/12/2026, decidida.** O DeskFlow é o suporte de uma empresa que vende um sistema de gestão para o
agronegócio. Todo chamado diz a qual módulo desse sistema se refere: Vendas, Estoque, Fiscal, Financeiro,
Receituário agronômico ou Outro (RF-03), e a lista filtra por ele (RF-04). É um enum, como a prioridade.

**Por quê:** um cenário concreto torna os chamados de exemplo verossímeis, e o módulo permite ver só os
chamados de uma área, o que a busca no texto não garante. "Outro" existe porque o campo é obrigatório, e um
pedido como "não consigo entrar no sistema" não é de nenhuma área. Entra na Entrega 1 porque ainda não há banco,
API nem tela para mudar junto.

**Custo aceito:** um campo obrigatório a mais para quem abre, um módulo novo exige publicar outra versão, e quem
marcar "Outro" sem necessidade deixa o filtro menos preciso.
**Descartadas:** só o cenário, sem o campo, que não mudaria nada no sistema; cadastro de módulos no banco, que
pediria mais uma tabela, rotas e tela; e trocar o tema por ordens de serviço ou por um ERP, que refaria os
requisitos.

## D16: o comentário é guardado sem os espaços das pontas

**18/12/2026, decidida.** `Ticket.Comentar` remove os espaços do começo e do fim do texto (RN-06).

**Por quê:** título e descrição já são guardados assim, e os três textos do chamado seguem a mesma regra.

**Custo aceito:** um trecho colado que começa com recuo perde o da primeira linha. **Descartada:** guardar o
texto como veio, que deixaria o comentário diferente dos outros dois campos sem motivo.

## D17: o nome do usuário é guardado sem os espaços das pontas

**18/12/2026, decidida.** `Usuario.Criar` remove os espaços do começo e do fim do nome (RF-01).

**Por quê:** o e-mail e os textos do chamado já são guardados assim, e um espaço na ponta nunca faz parte do nome.

**Custo aceito:** o nome devolvido no cadastro pode não ser idêntico ao digitado. **Descartada:** guardar o nome
como veio, que deixaria o espaço aparecer na tela e atrapalhar a ordenação.

## D18: sem banco, os chamados ficam numa classe própria, em memória

**18/12/2026, decidida.** Na Entrega 2, uma classe concreta e sem interface guarda os chamados. Ela é Singleton e
fica na `Application`, porque a `Infrastructure` só nasce na Entrega 3. O serviço que a usa já nasce Scoped.

**Por quê:** o caso de uso fica separado de onde os dados moram, e na Entrega 3 o serviço troca só de onde lê e
grava. Não contraria a D10: é provisória, e o `IAppDbContext` a substitui.

**Custo aceito:** uma classe que a Entrega 3 apaga, dados que somem ao reiniciar e nenhuma proteção quando duas
requisições mudam o mesmo chamado ao mesmo tempo, o que só chega com o RNF-10. **Descartada:** a lista dentro do
serviço, que o obrigaria a ser Singleton e a mudar quase inteiro na Entrega 3.

## D19: o Id do chamado é o número dele, um `int` gerado por quem guarda

**18/12/2026, decidida.** O número que a lista mostra (RF-04) é o mesmo `{id}` das rotas: um `int` sequencial, a
partir de 1. Na Entrega 2 ele é a chave da classe que guarda os chamados (D18). O `Ticket` só ganha a propriedade
`Id` na Entrega 3, quando o banco passa a gerá-la.

**Por quê:** o domínio não carrega um número que ainda não tem quem gere, e nenhum teste da Entrega 1 muda.

**Custo aceito:** na Entrega 2 o serviço leva o número ao lado do chamado, e esse trecho muda na Entrega 3.
**Descartadas:** receber o número em `Ticket.Abrir`, que mudaria os testes do `Ticket` e pediria uma `SEQUENCE` no banco;
e preencher um `Id` de setter privado por reflection, que seria código provisório e indireto.

## D20: o usuário fixo da Entrega 2 entra por `IUsuarioAtual`

**18/12/2026, decidida.** A interface nasce na `Application`, e a `Api` a implementa devolvendo sempre a mesma
pessoa. Na Entrega 4, a implementação passa a ler o token.

**Por quê:** o serviço já pergunta quem é o usuário ao lugar certo, e a Entrega 4 troca só a resposta.

**Custo aceito:** até a Entrega 4, as rotas ficam sem `[Authorize]`, que sem autenticação configurada faz a
requisição falhar, e 401, 403 e a visibilidade (RN-07) não têm teste. **Descartadas:** escolher a pessoa na
configuração, sem efeito enquanto o perfil não é conferido; e um esquema de autenticação falso, código de
segurança que a Entrega 4 jogaria fora.

## D21: os testes de integração começam na Entrega 2, ainda sem banco

**18/12/2026, decidida.** O projeto `tests/DeskFlow.IntegrationTests` nasce com a API e usa o
`WebApplicationFactory`. O Testcontainers entra nele na Entrega 3, com o banco.

**Por quê:** cada rota começa por um teste que faz a requisição, e código de resposta, cabeçalho e JSON ficam
conferidos desde a primeira.

**Custo aceito:** um projeto e um pacote a mais agora, e a partir da Entrega 3 esses testes exigem o Docker aberto.
**Descartada:** testar só o serviço, nos testes unitários, e conferir as rotas à mão.

## D22: a lista já nasce ordenada e paginada, no formato final

**18/12/2026, decidida.** Na Entrega 2, a lista sai na ordem do RF-04 e no formato da seção 4, com a conta feita em
memória. Filtros e busca chegam na Entrega 3, que também leva a paginação para o SQL.

**Por quê:** o contrato não muda quando o banco entrar, e os testes da lista continuam valendo.

**Custo aceito:** a paginação é escrita duas vezes. **Descartada:** devolver um array só ordenado, que mudaria o
formato da resposta e os testes na Entrega 3.

## D23: as pessoas saem na resposta como objeto com `id` e `nome`

**18/12/2026, decidida.** Vale para `solicitante`, `responsavel` e `autor`. Sem responsável, o campo vem `null`.

**Por quê:** a tela mostra o nome e usa o `id` para saber se o chamado é de outra pessoa (RF-07).

**Custo aceito:** um DTO a mais, e na Entrega 2 o nome é sempre o do usuário fixo. **Descartadas:** só o Id, que
mostraria um `Guid` e mudaria o contrato na Entrega 3; e só o nome, que confundiria dois atendentes com o mesmo
nome.

## D24: o tamanho dos textos é contado sem os espaços das pontas

**18/12/2026, decidida.** Completa a D11. O DTO tira os espaços do começo e do fim ao receber título, descrição e
comentário, e o limite vale para o texto que será guardado.

**Por quê:** sem isso, `"  ab  "` teria 6 caracteres, passaria na validação e seria guardado como `"ab"`, menor que o
mínimo do RF-03.

**Custo aceito:** os espaços são tirados no DTO e de novo no domínio, que continua se protegendo sozinho.
**Descartada:** contar o texto como chegou, que deixaria passar esse caso.

## D25: um `TicketService` com um método por caso de uso

**18/12/2026, decidida.** Abrir, listar, detalhar, assumir, mudar status e comentar ficam numa classe só, na
`Application`, sem interface.

**Por quê:** são seis operações sobre o mesmo chamado, lidas num arquivo só. Uma interface com uma única
implementação não resolveria problema nenhum.

**Custo aceito:** a classe cresce quando chegarem filtros, acesso e banco. **Descartada:** uma classe por caso de
uso, com seis registros na injeção de dependência e um controller cheio de parâmetros.

## D26: a API só aceita enum pelo nome exato, com conversor próprio

**18/12/2026, decidida.** Um `JsonConverter` da `Api` aceita só o nome exato do valor, como `Alta`, e recusa o resto
com 400 (seção 4).

**Por quê:** o conversor padrão do .NET aceita uma lista separada por vírgula e combina os números deles. `"Baixa, Media"`
abriria um chamado com prioridade Alta, e `"Baixa, Critica"` daria 500.

**Custo aceito:** uma classe a mais, e a documentação da API deixa de listar sozinha os valores possíveis.
**Descartada:** o conversor padrão, com essa falha registrada como limitação conhecida.

## D27: página além da última devolve 200 com a lista vazia

**19/12/2026, decidida.** Em `GET /api/tickets`, uma página maior que `totalPaginas` responde 200, com `itens` vazio e
`total` e `totalPaginas` corretos (RF-04).

**Por quê:** o pedido é válido, e a lista pode encolher enquanto a pessoa navega. Com os totais na resposta, a tela sabe
para qual página voltar.

**Custo aceito:** um número de página errado não é apontado como erro. **Descartadas:** 400, que trataria como inválido
um pedido que valia um minuto antes; e 404, que aqui já quer dizer chamado inexistente.

## D28: corpo maior que o limite do servidor devolve 413

**19/12/2026, decidida.** Uma requisição com o corpo acima do limite padrão do servidor, de 30 MB, responde 413 em
`ProblemDetails` e não vai para o log como erro inesperado (seção 4).

**Por quê:** o erro é de quem enviou, e não do sistema. Como 500, ele apontaria um defeito que não existe e encheria o
log de alarme falso.

**Custo aceito:** um código a mais no contrato e mais um caso no tratamento de erros. **Descartada:** manter o 500, que
não pede código nenhum, mas culpa o sistema por um pedido inválido.

## D29: os usuários de exemplo guardam um marcador no lugar do hash até a Entrega 4

**19/12/2026, decidida.** O RNF-12 pede um usuário de cada perfil já na Entrega 3, e o `Usuario` exige um hash. Até o
login existir, eles guardam um texto fixo que não é hash de senha nenhuma.

**Por quê:** o hash de verdade só tem sentido com o login que o confere, e os dois chegam juntos na Entrega 4.

**Custo aceito:** na Entrega 4, o banco de desenvolvimento precisa ser recriado para esses usuários conseguirem entrar.
**Descartadas:** gerar o hash já agora, que anteciparia o RNF-13 sem login que o use nem teste que o prove; e criar só o
usuário fixo, que deixaria o RNF-12 pela metade e todos os chamados de exemplo com a mesma pessoa.

## D30: o usuário fixo existe no banco com o mesmo Id, gravado por quem prepara os dados

**19/12/2026, decidida.** Completa a D20. As chaves estrangeiras exigem que a pessoa do `UsuarioFixo` exista no banco, e
`Usuario.Criar` sempre sorteia um Id. A carga de desenvolvimento e a preparação dos testes trocam esse Id pelo EF Core,
antes de salvar. Ela é a Agente do RNF-12, porque assume chamados e muda o status.

**Por quê:** o domínio não muda por algo provisório, e os testes que usam o Id do `UsuarioFixo` continuam valendo.

**Custo aceito:** um trecho indireto, que grava um Id por fora da classe e sai na Entrega 4, junto com o `UsuarioFixo`.
**Descartadas:** `Usuario.Criar` receber o Id, que mudaria o domínio e os testes da Entrega 1; o `UsuarioFixo` ler o banco,
com uma consulta a mais nas requisições; e inserir a pessoa na migration, que a levaria para produção.

## D31: a regra do atraso para o SQL fica no `Ticket`, ao lado de `EstaAtrasado`

**19/12/2026, decidida.** O EF Core não traduz `EstaAtrasado` para SQL. Um método estático do `Ticket` devolve a mesma
condição (RN-02) como `Expression`, que ele traduz, e o filtro de atrasados e o painel usam esse método. Um teste unitário
compara as duas formas.

**Por quê:** a regra continua no domínio (RNF-02), e quem mudar uma forma vê a outra no mesmo arquivo. `Expression` é do
próprio .NET, então o `Domain` segue sem pacote (RNF-01).

**Custo aceito:** a regra escrita duas vezes, com um recurso menos comum do C#. **Descartadas:** um filtro na `Application`,
que deixaria a regra em duas camadas; e repetir a condição em cada consulta, com uma cópia no filtro e outra no painel.

## D32: a busca diferencia acento, com a collation declarada nas colunas

**19/12/2026, decidida.** Título e descrição usam `Latin1_General_100_CI_AS`: a busca não diferencia maiúsculas, como pede o
RF-04, e diferencia acento. A collation é a regra do SQL Server para comparar e ordenar texto.

**Por quê:** fica no que o requisito pede, e declarar a collation evita que a busca dependa de como o servidor foi
configurado.

**Custo aceito:** `nao` não encontra `não`. **Descartadas:** ignorar acento, com a collation `CI_AI`, que ampliaria o
RF-04; e usar a collation padrão do servidor, que hoje dá o mesmo resultado, mas pode mudar em outro.

## D33: o painel nasce com EF Core, já atrás de `IPainelConsulta`

**19/12/2026, decidida.** A interface do RNF-06 nasce na `Application` na Entrega 3, e a `Infrastructure` a implementa com
EF Core. O Dapper a substitui na Entrega 8.

**Por quê:** a Entrega 8 troca uma classe só, e os testes do painel continuam valendo para conferir a troca.

**Custo aceito:** a consulta é escrita duas vezes, e até lá a interface tem uma implementação só. **Descartada:** consultar
pelo `IAppDbContext`, na `Application`, com um arquivo a menos agora, mas que a Entrega 8 apagaria.

## D34: o painel responde uma lista por status e o total de atrasados

**19/12/2026, decidida.** `GET /api/painel` devolve `porStatus`, com cinco itens de `status` e `quantidade` na ordem do
fluxo da RN-03, e `atrasados`, um número (RF-09).

```json
{
  "porStatus": [
    { "status": "Aberto", "quantidade": 4 },
    { "status": "EmAtendimento", "quantidade": 3 },
    { "status": "AguardandoCliente", "quantidade": 1 },
    { "status": "Resolvido", "quantidade": 2 },
    { "status": "Fechado", "quantidade": 0 }
  ],
  "atrasados": 2
}
```

**Por quê:** os nomes dos status são os mesmos do resto da API, e a tela percorre a lista com o rótulo que já usa no chamado.

**Custo aceito:** o tipo não garante que venham os cinco, e quem prova isso é o teste. **Descartada:** um campo por status,
que o compilador garantiria, mas que repetiria o enum em outro formato e obrigaria a tela a escrever cada um.

## D35: enum na URL segue a regra do corpo, um valor por filtro

**19/12/2026, decidida.** Completa a D26. Em `GET /api/tickets`, `status`, `prioridade` e `modulo` aceitam só o nome exato,
uma vez cada. Número, minúscula, lista com vírgula e filtro repetido devolvem 400. Quem faz isso é um model binder da `Api`,
porque o conversor de JSON só vale para o corpo.

**Por quê:** o padrão do ASP.NET Core tem na URL a mesma falha que a D26 corrigiu no corpo: `?status=Aberto,EmAtendimento`
soma os números dos dois e filtra, sem avisar, por Aguardando cliente.

**Custo aceito:** uma classe a mais, e para ver dois status é preciso fazer duas consultas. **Descartadas:** aceitar vários
valores por filtro, que ampliaria o RF-04 e a tela; e manter o padrão, com a falha como limitação conhecida.

## D36: cada teste de integração tem o seu banco

**19/12/2026, decidida.** Completa a D21. Um contêiner só atende a execução inteira, e cada `ApiDeTeste` cria nele um banco
novo, com as migrations aplicadas.

**Por quê:** nenhum teste vê o dado de outro, os da Entrega 2 continuam valendo sem mudança, e todos seguem em paralelo.

**Custo aceito:** tempo. Num ensaio com os 91 testes de 19/12/2026, foram 27 segundos, contra 1 em memória, e cada teste
novo com banco soma o seu. **Descartada:** um banco só, limpo entre os testes. Levou 16 segundos, mas roda um teste por vez
e depende de um SQL de limpeza que precisa lembrar de cada tabela nova e de reiniciar a numeração.

## D37: a chave do comentário existe só no mapeamento

**19/12/2026, decidida.** A tabela de comentários tem um `Id` do tipo `int`, gerado pelo banco e declarado só na configuração
do EF Core (*shadow property*). A classe `Comentario` não muda.

**Por quê:** nenhuma regra nem rota usa esse número. Ele serve ao banco e para desempatar comentários do mesmo instante.

**Custo aceito:** quem lê só o domínio não sabe que a coluna existe, e a consulta a cita pelo nome, em texto.
**Descartada:** uma propriedade `Id`, como no `Ticket` (D19), que ficaria sem uso.

## D38: a busca ignora os espaços das pontas

**19/12/2026, decidida.** Segue a D24. `busca` perde os espaços do começo e do fim antes de ir para a consulta (RF-04).

**Por quê:** um espaço que veio junto ao colar o texto esconderia resultados sem explicação.

**Custo aceito:** não dá para procurar uma palavra isolada pondo espaços em volta dela. **Descartada:** buscar o texto como
veio.

## D39: a busca aceita até 120 caracteres

**20/12/2026, decidida.** Completa a D11. `busca` com mais de 120 caracteres, o mesmo máximo do título, devolve 400. O limite
conta o texto como chegou, com os espaços das pontas.

**Por quê:** o padrão do `LIKE` no SQL Server vai até 4000 caracteres. Acima disso ele recusa a consulta com o erro 8152, e a
API responderia 500 a um pedido que só é longo demais. Contar os espaços deixa a regra num atributo do parâmetro, como a da
página. O motivo da D24, que é o mínimo do título, não existe aqui.

**Custo aceito:** um trecho da descrição maior que isso precisa ser encurtado antes de buscar. **Descartadas:** 1.000
caracteres, que também caberia no `LIKE`, mas seria um número novo, sem origem nos requisitos; e não ter limite, que deixaria
o 500.

## D40: o hash da senha usa o `PasswordHasher` da Microsoft, com 220 mil iterações

**20/12/2026, decidida.** O RNF-13 pede hash com salt, sem dizer qual. A `Infrastructure` usa o `PasswordHasher`, do pacote
`Microsoft.Extensions.Identity.Core`: PBKDF2 com SHA-512 e um salt por senha. As iterações sobem do padrão de 100 mil para
220 mil, o número que a OWASP indica para esse algoritmo.

**Por quê:** é mantido pela Microsoft, gera o salt e compara o hash sozinho, e o resultado tem 84 caracteres, que cabem na
coluna. O número de iterações vai dentro do hash, então dá para aumentá-lo depois sem perder as senhas já guardadas.

**Custo aceito:** um pacote a mais e cerca de 80 ms de processador em cada login e cadastro. **Descartadas:** BCrypt, que só
usa os primeiros 72 bytes, enquanto o RF-01 aceita senha de até 100 caracteres; e Argon2, a primeira escolha da OWASP, mas que
depende de um pacote de terceiros e de ajustar memória e tempo.

## D41: o token é criado com o `JsonWebTokens` e validado pelo `JwtBearer`

**20/12/2026, decidida.** Quem cria o token do RNF-14 é o pacote `Microsoft.IdentityModel.JsonWebTokens`, na `Infrastructure`.
Quem o valida nas requisições é o `Microsoft.AspNetCore.Authentication.JwtBearer`, na `Api`.

**Por quê:** o `JwtBearer` é o do próprio ASP.NET Core e já traz o outro pacote, então os dois lados usam a mesma biblioteca.

**Custo aceito:** há menos exemplos dela na internet. **Descartada:** `System.IdentityModel.Tokens.Jwt`, mais comum em
tutoriais, que seria mais um pacote, com a API antiga da mesma família.

## D42: o token leva o Id, o nome e o perfil

**20/12/2026, decidida.** Completa a D8, que já põe o perfil no token. O e-mail fica de fora.

**Por quê:** o Id diz quem é a pessoa, e o nome evita uma consulta ao abrir um chamado e ao comentar, em que a resposta mostra
quem fez.

**Custo aceito:** o conteúdo do token é assinado, e não cifrado: quem tiver um consegue ler o nome. **Descartada:** só Id e
perfil, que pediria ler o nome no banco nessas duas rotas.

## D43: o cadastro confere o e-mail de novo quando o banco recusa a gravação

**20/12/2026, decidida.** O caso de uso pergunta se o e-mail existe antes de gravar. Se mesmo assim o banco recusar, ele
pergunta outra vez: se o e-mail agora existe, é `ConflitoException`, que vira 409 (RF-01). Se não, o erro segue como veio.

**Por quê:** quem decide é o índice único (RN-08), porque dois cadastros simultâneos passam juntos pela primeira pergunta. A
segunda só descobre se foi ele que recusou, sem que a `Application` conheça os números de erro do SQL Server.

**Custo aceito:** uma consulta a mais, só nessa falha rara. **Descartada:** o `AppDbContext` traduzir o erro 2601, que o
obrigaria a descobrir qual índice falhou para dar a mensagem certa.

## D44: até a Entrega 5, o formato do e-mail é conferido com `[EmailAddress]`

**20/12/2026, decidida.** O cadastro usa o atributo do .NET no DTO. O formato completo da RN-08 chega com o `Email` como objeto
de valor, na Entrega 5.

**Por quê:** uma linha já barra o erro comum, como `ana`, e a regra é escrita uma vez só, no domínio.

**Custo aceito:** o atributo aceita `Ana <ana@empresa.com>`, que a RN-08 proíbe. O critério do RF-01 sobre esses campos fica
aberto até a Entrega 5. **Descartadas:** a regra completa já no DTO, que a Entrega 5 reescreveria no `Email`; e não conferir
nada, que gravaria qualquer texto, e o `Email` poderia recusá-lo depois, ao ler do banco.

## D45: a senha dos usuários de exemplo é uma constante pública

**20/12/2026, decidida.** Os três usuários do RNF-12 têm a mesma senha, escrita no código da carga de desenvolvimento.

**Por quê:** quem clona o projeto entra sem configurar nada. Ela não protege dado nenhum, então não é um segredo do RNF-15.

**Custo aceito:** qualquer pessoa conhece a senha, e a API em `Development` não pode ficar aberta para a internet.
**Descartada:** user-secrets, com mais um passo para quem clona e mais uma configuração nos testes.

## D46: os testes se autenticam com um token do gerador da própria API

**20/12/2026, decidida.** O teste grava a pessoa no banco e pede o token dela ao mesmo gerador que o login usa.

**Por quê:** a validação do token é a de verdade, e só os testes de login e de cadastro pagam o cálculo do hash.

**Custo aceito:** esses testes não passam pela rota de login, que tem os seus. **Descartadas:** login de verdade em cada teste,
com dois cálculos de hash em cada um; e um esquema falso de autenticação, com o qual os testes passariam mesmo com o JWT mal
configurado.

## D47: o painel ganha um `PainelService`, que confere o perfil

**20/12/2026, decidida.** Rota de atendente tem a policy no controller e a verificação no caso de uso, e o painel não tinha caso
de uso: o controller chamava `IPainelConsulta` direto. O `PainelService`, na `Application`, confere o perfil e chama a consulta.

**Por quê:** a permissão (RF-09) fica fora da consulta, e a troca pelo Dapper, na Entrega 8, não mexe nela.

**Custo aceito:** uma classe pequena a mais. **Descartadas:** conferir na `PainelConsulta`, que a Entrega 8 precisaria lembrar
de repetir; e só a policy, que abriria uma exceção na regra.

## D48: a senha vale como foi digitada, com os espaços das pontas

**20/12/2026, decidida.** Nome e e-mail perdem os espaços das pontas antes de o tamanho ser contado (D17, RN-08). A senha não
perde, e o limite de 8 a 100 do RF-01 conta todos os caracteres.

**Por quê:** na senha, um espaço pode ser intencional, e tirá-lo mudaria em silêncio o que a pessoa escolheu.

**Custo aceito:** quem colar a senha com um espaço a mais não entra. **Descartada:** tratar a senha como os outros textos.

## D49: o login não iguala o tempo de resposta

**20/12/2026, decidida.** E-mail inexistente e senha errada devolvem a mesma resposta (RF-02), mas a primeira sai mais rápido,
porque não há hash para conferir.

**Por quê:** o 409 do cadastro (RF-01) já revela se um e-mail existe, então esconder isso só no tempo do login não protegeria
nada.

**Custo aceito:** medindo o tempo, dá para descobrir se um e-mail está cadastrado. **Descartada:** conferir um hash falso quando
o e-mail não existe, um trecho a mais sem ganho enquanto o cadastro responder 409.

## D50: o formato do e-mail é conferido com o `MailAddress` do .NET

**20/12/2026, decidida.** A RN-08 pede só o endereço, sem dizer como conferir. O `Email` entrega o texto já normalizado ao
`MailAddress.TryCreate`, e ele vale quando o endereço lido é igual ao texto inteiro.

**Por quê:** a comparação é a própria regra, porque em `Ana <ana@empresa.com>` o endereço lido é só uma parte do texto. O
`MailAddress` é do próprio .NET, então o `Domain` segue sem pacote (RNF-01).

**Custo aceito:** passam `ana@empresa`, sem ponto no domínio, e formas raras, como `ana@[127.0.0.1]`. **Descartadas:** exigir
também o ponto, uma regra que a RN-08 não tem; e uma regra escrita à mão, com mais casos para manter, em que o esquecido
passaria.

## D51: o cadastro recusa e-mail inválido com 400, por um atributo que pergunta ao `Email`

**20/12/2026, decidida.** Substitui o `[EmailAddress]` da D44. Um atributo de validação próprio, na `Application`, pergunta ao
`Email` se o texto vale, e o erro sai como 400, no campo `email` (seção 4).

**Por quê:** a regra continua escrita só no domínio, e a pessoa vê o erro ao lado do campo, junto com os dos outros.

**Custo aceito:** uma classe a mais, e o mesmo texto conferido duas vezes, na entrada e ao criar o `Email`. **Descartadas:**
deixar a `DomainException` virar 422, que não diz qual campo errou; e manter o `[EmailAddress]`, com o 422 só para o que ele
deixa passar, que daria dois códigos para o mesmo erro.

## D52: o limite de 200 do e-mail fica no `Email`, numa constante só

**20/12/2026, decidida.** Exceção à D11. A RN-08 inclui o limite, e a seção 5 dos requisitos diz que o `Email` se valida ao ser
criado. Ele recusa mais de 200 caracteres, sem contar os espaços das pontas, e o DTO e a coluna usam a constante dele.

**Por quê:** os requisitos mandam (D1), e com uma constante o número continua num lugar só, que era o motivo da D11.

**Custo aceito:** o e-mail segue uma regra diferente da dos outros textos, e o teste do limite da coluna precisa gravar por SQL,
porque não dá mais para criar um `Usuario` assim. **Descartada:** manter a D11, com um `Email` que a RN-08 proíbe e que só o
banco recusaria.

## D53: o e-mail lido do banco também é conferido

**20/12/2026, decidida.** Resolve o risco citado na D44. A conversão do EF Core cria o `Email` pelo mesmo caminho do cadastro, e
um valor gravado que a regra recusa lança exceção ao ser lido.

**Por quê:** não existe caminho que crie um `Email` inválido, nem a partir do banco. Hoje nenhuma rota chega a essa exceção: só
o login lê o e-mail, e ele só procura endereço válido. Quem tiver um e-mail desses recebe o 401 de sempre.

**Custo aceito:** um banco de desenvolvimento com um e-mail assim, cadastrado à mão, precisa ser recriado com
`docker compose down -v`. Uma consulta futura que liste os e-mails, como a do RF-11, falharia inteira por causa de um só.
**Descartada:** um segundo caminho de criação, sem conferir, que qualquer código poderia usar.

## D54: `Usuario.Criar` recebe o `Email` já criado

**20/12/2026, decidida.** O parâmetro deixa de ser texto.

**Por quê:** o compilador impede criar um `Usuario` com e-mail não conferido, e o cadastro usa o mesmo objeto para procurar o
repetido e para gravar.

**Custo aceito:** as 26 chamadas dos testes, em 9 arquivos, mudam. **Descartada:** receber o texto e criar o `Email` dentro, sem
mexer nos testes, mas conferindo mais uma vez o que o cadastro já conferiu.

## D55: o evento é publicado por um interceptor do EF Core

**20/12/2026, decidida.** Completa a D10. Um `SaveChangesInterceptor`, na `Infrastructure`, entrega ao tratador os eventos dos
chamados logo depois da gravação (RF-10).

**Por quê:** o EF Core já avisa quando terminou de salvar, e nem o `AppDbContext` nem o caso de uso mudam. Um contexto criado à
mão num teste não publica nada.

**Custo aceito:** quem lê só o `TicketService` ou o `AppDbContext` não vê que algo acontece depois de salvar. **Descartada:**
publicar no `SaveChangesAsync` do `AppDbContext`, com tudo à vista num método, mas com o tratador no construtor e em todo lugar
que cria o contexto à mão.

## D56: o tratador tem uma interface só do `TicketResolvido`

**20/12/2026, decidida.** A `Application` define a interface que trata esse evento e a classe que registra o convite no log.

**Por quê:** há um evento e um tratador. A interface existe porque o teste da falha (RF-10) precisa pôr no lugar dele um que
falha.

**Custo aceito:** um segundo evento pediria outra interface, ou a troca por uma genérica. **Descartada:** uma interface genérica,
com uma marca comum aos eventos, que precisaria de reflection para achar o tratador pelo tipo, tudo para um evento só.

## D57: os chamados de exemplo não disparam eventos

**20/12/2026, decidida.** Cinco dos chamados do RNF-12 são resolvidos antes de salvar. A carga de desenvolvimento descarta os
eventos deles antes de gravar.

**Por quê:** ninguém resolveu nada agora. Além disso, o número do chamado vem do banco (D19) e ainda é zero quando o evento
nasce: o log mostraria cinco convites para o chamado 0.

**Custo aceito:** uma linha a mais na carga. **Descartada:** deixar os convites no log, sem código nenhum, mas com um aviso falso
na primeira vez que alguém roda o projeto.

## D58: o front lê o endereço da API de uma variável do Vite

**20/12/2026, decidida.** O cliente Axios lê `import.meta.env.VITE_API_URL`, que em desenvolvimento vale `http://localhost:5280`
num `web/.env.development` versionado. O `.gitignore` ganha uma exceção para esse arquivo, que não guarda segredo.

**Por quê:** é o jeito do Vite de mudar um valor por ambiente, e o front chama a API direto, pela origem que o CORS já libera
(RNF-16).

**Custo aceito:** uma exceção na regra que ignora todo `.env.*`, e um cuidado: o que começa com `VITE_` vai para o código entregue
ao navegador, e por isso nunca pode ser segredo. O build de produção não lê esse arquivo, e o da Entrega 9 recebe o endereço de
outro jeito. **Descartadas:** o proxy do Vite, sem endereço no código, mas que deixaria o CORS sem uso em desenvolvimento e pediria
outro proxy no contêiner; e o endereço fixo no código, que mudaria código para trocar de ambiente.

## D59: a sessão do navegador vale até sair ou até um 401

**20/12/2026, decidida.** RF-02. A sessão é o que o login e o cadastro devolvem, o token, o nome e o perfil, guardado numa chave
do `localStorage` (seção 8 dos requisitos). A store do Pinia a lê de volta ao recarregar a página e confia nela. Só o botão Sair e
um 401 da API a apagam.

**Por quê:** quem sabe se o token vale é a API, e o interceptor do Axios já trata o 401 num lugar só (seção 6.2 dos requisitos).

**Custo aceito:** com o token vencido, uma tela que não chama a API ainda abre, até a próxima requisição voltar 401.
**Descartada:** ler também o `exp` de dentro do token e recusar a sessão vencida na guarda de rota, que pediria decodificar o JWT
no front e deixaria a decisão com o relógio da máquina de quem usa, que pode estar errado.

## D60: a tela pedida vai na URL do login

**20/12/2026, decidida.** RF-02. A guarda de rota e o 401 levam a `/login?redirect=`, com o caminho da tela pedida, e o login vai
para lá depois de entrar. Só vale um caminho do próprio front: qualquer outro valor leva a `/tickets`.

**Por quê:** o destino sobrevive a recarregar a página, sem estado guardado em lugar nenhum.

**Custo aceito:** o valor vem da URL e precisa ser conferido, para que um link não leve a outro site depois do login.
**Descartada:** guardar a tela pedida na store, com o endereço limpo, mas que se perderia ao recarregar a tela de login.

## D61: os testes do front usam o Vue Test Utils e o `vi.mock`

**20/12/2026, decidida.** Seção 7 dos requisitos. O Vitest monta as telas com o `@vue/test-utils`, num `jsdom`, os dois
instalados pelo create-vue. Nos testes de tela, as funções de `api/` são trocadas por `vi.mock`; nos do cliente Axios, um
`adapter` falso, recurso do próprio Axios, faz o papel da API.

**Por quê:** nenhum pacote além dos que o gerador do projeto instala, e o `vi.mock` é do próprio Vitest.

**Custo aceito:** o teste procura os elementos por seletor e fica mais preso à estrutura do componente. **Descartadas:** a Testing
Library, que procura por rótulo e texto, como o usuário, com um pacote a mais; e o MSW, que finge a rede e passaria pelos
interceptores de verdade, com um pacote e um servidor falso a configurar.

## D62: o CI do front usa o Node 24

**20/12/2026, decidida.** RNF-21. O job do front no `ci.yml`, ao lado do back (D12), usa `node-version: 24.x`, a versão da máquina
do mantenedor, como o back usa `dotnet-version: 10.0.x`.

**Por quê:** o CI confere com a mesma versão de quem escreve, e ela fica num lugar só.

**Custo aceito:** nada avisa quem roda o front com outro Node. **Descartada:** um `web/.nvmrc` lido pelo CI, que só ajudaria quem
usa um gerenciador de versões do Node.

## D63: sair numa aba leva as outras ao login

**20/12/2026, decidida.** RF-02. O `App.vue` ouve o evento `storage`, que o navegador dispara nas outras abas quando uma muda o
`localStorage`, e manda a store ler a sessão de novo. Sem sessão, a aba vai a `/login?redirect=`, com a tela atual, como no 401
(D60). As telas públicas ficam onde estão.

**Por quê:** cada aba tem a sua store, que só lia o `localStorage` ao ser criada (D59). Depois do Sair, outra aba aberta seguia
mostrando as telas e enviando o token até alguém recarregar a página.

**Custo aceito:** o evento não diz por que a sessão acabou, então a aba leva o `redirect` também quando a pessoa clicou em Sair na
outra. **Descartada:** deixar cada aba com a sua sessão até recarregar ou receber um 401, sem código a mais, mas com um Sair que só
vale para uma aba.

## D64: o login e o cadastro devolvem também o Id da pessoa

**20/12/2026, decidida.** Completa a D23 e a D59. O `AcessoResponse` ganha o campo `id`, que a sessão do navegador guarda com o
resto. O RF-01 e o RF-02 passam a citá-lo quando o código mudar.

**Por quê:** a tela só mostra "Assumir para mim" se o chamado for de outra pessoa (RF-07) e compara pelo Id do responsável. Sem
essa mudança, o front não sabe qual é o Id de quem entrou.

**Custo aceito:** a entrega das telas mexe uma vez na API, e o Id passa a existir em dois lugares, na resposta e dentro do
token. **Descartadas:** ler o Id de dentro do token, sem mudar a API, mas decodificando o JWT no navegador e prendendo a tela ao
formato interno dele; e mostrar o botão sempre, sem código a mais, mas contra o RF-07.

## D65: os filtros e a página da lista ficam na URL

**20/12/2026, decidida.** RF-04. Os filtros, a busca e a página são parâmetros de `/tickets`, com os nomes da API, como em
`/tickets?status=Aberto&pagina=2`. O composable da lista os lê da rota. Na URL do front, valor desconhecido ou repetido num
filtro conta como sem filtro, e página que não é um número maior que zero conta como 1.

**Por quê:** a lista sobrevive a recarregar, o Voltar do navegador retorna do detalhe à mesma página, e o `redirect` do login
(D60) traz os filtros de volta quando o token vence.

**Custo aceito:** o valor vem da URL, que qualquer pessoa pode editar, e precisa ser conferido antes de ir à API. Um valor
errado é ignorado sem aviso. **Descartada:** guardar tudo só no estado da tela, com menos código, mas que voltaria à página 1,
sem filtros, ao recarregar, ao sair do detalhe ou ao entrar de novo.

## D66: o front usa CSS próprio, sem biblioteca

**20/12/2026, decidida.** RNF-18. Um arquivo global guarda as cores, os espaços e os elementos que se repetem, como campo, botão
e mensagem de erro. O que é de um componente só fica no `<style scoped>` dele.

**Por quê:** são seis telas simples, nenhum pacote entra, e cada linha de estilo se explica.

**Custo aceito:** mais CSS escrito à mão e um visual mais simples. **Descartadas:** o Pico CSS, que estiliza o HTML quase sem
classes, mas deixaria o selo e a paginação como CSS próprio por cima dele; o Tailwind CSS, com um plugin do Vite e muitas
classes no template; e uma biblioteca de componentes, como PrimeVue ou Vuetify, uma dependência grande que traria prontos o selo
e a paginação que a seção 7 dos requisitos manda testar.

## D67: o cliente que abre o painel vai para os chamados

**20/12/2026, decidida.** RF-09. Quando um Cliente abre `/painel`, digitando o endereço ou pelo `redirect` do login, a guarda do
router o leva a `/tickets`. Quem não tem sessão continua indo primeiro ao login (D60).

**Por quê:** é o destino que o endereço desconhecido já tem (seção 6.5 dos requisitos), e o painel não existe para ele.

**Custo aceito:** a pessoa não é avisada do motivo. A guarda usa o perfil guardado no navegador, que pode ser editado: quem
protege os números é o 403 da API. **Descartadas:** uma tela de acesso negado, mais clara, mas que os requisitos não listam; e
abrir a tela com a mensagem do 403, que contraria a seção 6.5 e faz uma chamada que já se sabe recusada.

## D68: a busca só dispara com Enter ou com o botão

**20/12/2026, decidida.** RF-04. O campo de busca fica num formulário, com o botão Buscar. Os outros filtros valem assim que
mudam.

**Por quê:** uma busca é uma chamada à API, e o teste não depende de relógio.

**Custo aceito:** um gesto a mais. **Descartada:** buscar enquanto a pessoa digita, com uma espera depois da última tecla, mais
fluido, mas com um temporizador para escrever, limpar e controlar nos testes, e mais chamadas à API.

## D69: em tela estreita, a tabela de chamados vira blocos

**20/12/2026, decidida.** RF-04 e RNF-18. A lista é uma `<table>` só. Quando a tela é estreita, o CSS empilha os dados de cada
linha, cada um com o seu nome.

**Por quê:** a linha tem até sete dados, que não cabem em 375 px, e assim o prazo e o atraso ficam à vista também no celular.

**Custo aceito:** uma *media query* e o nome do dado repetido no HTML de cada célula. **Descartada:** deixar a tabela rolar para
o lado, com uma linha de CSS, mas que esconderia à direita justamente o prazo e o atraso.

## D70: a lista recarrega quando outra pessoa entra em outra aba

**21/12/2026, decidida.** RN-07 e RF-04. Completa a D63. Quando a sessão passa a ser de outra pessoa, a lista de chamados busca os
dados de novo, com o token dela. O detalhe segue a D90, o painel, a D91, e a tela
de usuários, a D92.

**Por quê:** a store relê a sessão e o cabeçalho troca de nome, mas a tela continua montada, com os chamados da pessoa anterior
até alguém recarregar a página.

**Custo aceito:** o composable da lista passa a acompanhar também a sessão, além da URL. **Descartada:** deixar a lista como está
até recarregar a página, sem código a mais, mas com os chamados de uma pessoa debaixo do nome de outra.

## D71: na tela do chamado, comentar e mudar o status esperam um pelo outro

**21/12/2026, decidida.** RF-07 e RF-08. Enquanto um comentário espera a API, as ações do chamado ficam desabilitadas. Enquanto
uma ação espera, inclusive a nova busca do chamado que vem depois dela, o botão Comentar fica desabilitado, e o texto continua
editável.

**Por quê:** a nova busca de uma ação troca o chamado inteiro na tela, e o comentário do 201 entra no fim da lista. Quando as duas
respostas se cruzam, o comentário some da tela ou aparece repetido até alguém recarregar a página. Com uma espera por vez, elas não
se cruzam, qualquer que seja a ordem em que chegam.

**Custo aceito:** a tela passa a saber que o formulário está enviando, e a pessoa espera uma resposta curta para usar o outro botão.
**Descartadas:** buscar o chamado de novo também depois de comentar e deixar valer só a última busca, com um GET a mais por
comentário e o controle de qual busca é a última; e juntar as duas listas de comentários, que precisaria comparar autor, texto e
data para achar o mesmo comentário, porque ele não tem Id na resposta.

## D72: o painel abre a própria conexão para o Dapper

**22/12/2026, decidida.** RNF-06. Completa a D33. A `PainelConsulta` cria uma `SqlConnection` com a connection string `Default`,
lida do `IConfiguration`, e a descarta com `await using`, como já diz `.claude/rules/persistencia.md`. Ela deixa de receber o
`AppDbContext`.

**Por quê:** o lado da leitura deixa de depender do EF Core, que é o CQRS leve da seção 6.2 dos requisitos: EF Core para escrever
e Dapper para o painel.

**Custo aceito:** a consulta conhece o nome `Default`, que o `Program.cs` também lê para o `AppDbContext`. **Descartada:** a
conexão do contexto, com `Database.GetDbConnection()`, sem nada novo além do SQL, mas com o painel ainda preso ao EF Core e sem
`await using`, porque quem fecha essa conexão é o contexto.

## D73: com o Dapper, o teste do painel não conta os comandos

**22/12/2026, decidida.** RF-09. O teste `O_painel_usa_um_comando_so`, que conta os comandos pelo interceptor do EF Core, sai na
troca pelo Dapper. A consulta única passa a ser conferida na leitura do código e na revisão.

**Por quê:** o teste existia porque o LINQ do EF Core pode virar mais de um comando sem que isso apareça no código. Com o Dapper,
o SQL está escrito na classe, e uma chamada é um comando. O interceptor não vê o Dapper, e o teste ficaria vermelho sem defeito.

**Custo aceito:** nenhuma prova automática impede uma segunda consulta no futuro. **Descartada:** contar pelos eventos do
`DiagnosticListener` do SqlClient, filtrados pelo banco de cada teste (D36), que valeria para o EF Core e para o Dapper, mas com uma
classe de teste de uma API pouco comum, cujos nomes de evento são texto e podem mudar com a versão do pacote.

## D74: a regra do atraso ganha uma cópia no SQL do painel, citada no `Ticket`

**22/12/2026, decidida.** RN-02 e RNF-06. Muda a D31, que continua valendo para o filtro de atrasados. O SQL do painel escreve a
condição do atraso, com o momento do `TimeProvider` e os status como parâmetros. Os testes do painel que já existem, com o instante
exato do prazo e o chamado resolvido depois dele, provam que ela segue a RN-02. O comentário do `Ticket.AtrasadosEm` passa a citar
o SQL do painel.

**Por quê:** o Dapper não traduz `Expression`, e a consulta precisa ser uma só, com os atrasados contados junto com os status. O
comentário mantém o motivo da D31: quem mudar a regra no domínio acha as outras formas.

**Custo aceito:** a regra passa a ter três formas, e a do SQL fica fora do teste unitário que compara as outras duas. O domínio
cita, num comentário, uma classe da `Infrastructure`, que ele não conhece no código. **Descartada:** a cópia só com os testes, sem
nada no domínio, em que quem muda a regra no `Ticket` não vê a terceira forma.

## D75: o `CLAUDE.md` não passa de 107 linhas

**22/12/2026, decidida.** RNF-24. O `CLAUDE.md` tem no máximo 107 linhas, as que tinha em 22/12/2026. A arquitetura entra numa
tabela curta, e sai o que repete outro arquivo ou envelheceu.

**Por quê:** "curto" precisa de um número que a revisão confira, e o arquivo é lido inteiro em toda sessão: cada linha a mais custa
contexto em todas elas.

**Custo aceito:** o teto é o tamanho de 22/12/2026, escolhido por ser conferível, e não por outro motivo. **Descartada:** só o
critério de conteúdo, sem repetir `.claude/rules/` e `docs/`, que deixaria o curto como opinião na revisão.

## D76: no Compose, a API roda em `Development`

**22/12/2026, decidida.** RNF-12 e RNF-20. O serviço da API no `docker-compose.yml` define `ASPNETCORE_ENVIRONMENT` como
`Development`. Ela aplica as migrations, cria os usuários e os chamados de exemplo e abre o Scalar, como no `dotnet run`. As portas
do Compose são publicadas só em `127.0.0.1`.

**Por quê:** quem clona o projeto entra e vê chamados com um comando (D9), sem código novo no `Program.cs`.

**Custo aceito:** o Compose é uma demonstração local, e não um modelo de produção: a senha dos exemplos é pública (D45), e por isso
as portas não saem da máquina. Fora de `Development`, continua sem haver quem aplique as migrations, o que uma hospedagem teria de
resolver. **Descartadas:** `Production` com uma opção que liga a carga, que mudaria o `Program.cs` e o RNF-12 e
deixaria o Scalar de fora; e `Production` com um contêiner só para as migrations, com mais uma imagem e um banco sem nenhum
atendente, em que ninguém veria o painel.

## D77: no contêiner, o nginx serve o front, e o endereço da API entra no build

**22/12/2026, decidida.** RNF-20. Completa a D58. O nginx serve os arquivos do `npm run build`, e o `VITE_API_URL` chega como
argumento do build da imagem, com `http://localhost:5280`. O navegador chama a API direto, pela origem que o CORS libera (RNF-16).

**Por quê:** é o mesmo caminho de desenvolvimento, do navegador à API pelo CORS, e o contêiner exercita o build de verdade.

**Custo aceito:** o endereço fica gravado nos arquivos, e trocá-lo exige gerar a imagem de novo. **Descartadas:** o nginx com proxy
de `/api`, cuja imagem serviria para qualquer endereço, mas com o CORS sem uso no Compose e um caminho diferente do de
desenvolvimento; e o servidor do Vite no contêiner, que ele não recomenda para publicar e que nunca exercitaria o build.

## D78: o `/health` só diz se a API está no ar

**22/12/2026, decidida.** RNF-19. O `/health` usa os health checks do ASP.NET Core, sem nenhuma conferência registrada: responde 200
enquanto a API responder, mesmo com o banco fora.

**Por quê:** é o que o RNF-19 pede, sem pacote novo.

**Custo aceito:** com o banco fora, o `/health` continua 200, e a falha só aparece nas outras rotas. **Descartada:** conferir também
o banco e responder 503, que mostraria se o sistema funciona de fato, mas com um pacote a mais, uma consulta por chamada e uma
mudança no texto do RNF-19.

## D79: quem espera o banco é o Compose, por um healthcheck

**22/12/2026, decidida.** RNF-20. O serviço `db` ganha um healthcheck, que faz uma consulta com o `sqlcmd` da própria imagem, e a API
só sobe quando ele está saudável, com `depends_on` e `condition: service_healthy`.

**Por quê:** o contêiner aparece como iniciado antes de o SQL Server aceitar conexão, e só uma consulta prova que ele está pronto.
Nenhum código muda.

**Custo aceito:** a espera só vale no Compose e só na subida, e depende do caminho do `sqlcmd` na imagem. **Descartada:** a API tentar
de novo ao iniciar, que valeria também fora do Compose, mas mudaria código, atrasaria o erro de uma configuração errada e, com o
`EnableRetryOnFailure`, não cobriria o painel, que usa Dapper.

## D80: o front do Compose responde na porta 5173

**22/12/2026, decidida.** RNF-16 e RNF-20. O front é publicado em `http://localhost:5173`, a mesma porta do `npm run dev`, e a API, em
`http://localhost:5280`, a mesma do `dotnet run`.

**Por quê:** a origem já está liberada em `appsettings.Development.json`, e o endereço é um só, com ou sem o Compose.

**Custo aceito:** o front do Compose e o `npm run dev` não ficam no ar juntos, nem a API do Compose e o `dotnet run`. Com a 5173
ocupada, o Vite passa sozinho para a 5174, que o CORS recusa. **Descartada:** a 8080, que deixaria os dois fronts no ar, mas pediria
uma origem a mais na configuração do CORS.

## D81: sem a chave do JWT no `.env`, o Compose não sobe

**22/12/2026, decidida.** RNF-15. A chave do JWT vem do `.env`, numa variável obrigatória no `docker-compose.yml`, como a senha do
banco. O `.env.example` mostra o nome dela, sem valor real.

**Por quê:** a mensagem diz o que falta antes de qualquer contêiner subir, do mesmo jeito para os dois segredos.

**Custo aceito:** o Compose confere o arquivo inteiro, e por isso até `docker compose up -d db` passa a exigir a chave, também de quem
roda a API com `dotnet run`. **Descartada:** aceitar a falta e deixar a API recusar iniciar, em que o banco e o front subiriam e o
motivo só apareceria no log da API.

## D82: o 409 do chamado cobre só requisições simultâneas

**22/12/2026, decidida.** RNF-10. O chamado ganha uma coluna `rowversion`. O EF Core compara, ao gravar, a versão lida na mesma
requisição, e a mudança que chega depois de outra recebe 409. A versão não sai na resposta nem volta na requisição. Como a chave do
comentário (D37), ela existe só no mapeamento.

**Por quê:** é o que o RNF-10 pede, sem mudar o contrato da API. A mudança de status feita sobre uma tela velha já recebe o 422 da
RN-03 quando não vale mais.

**Custo aceito:** com a tela aberta há minutos, "Assumir para mim" ainda troca o responsável sem avisar que ele mudou.
**Descartada:** a versão no detalhe, devolvida ao assumir e ao mudar o status, que pegaria esse caso, mas mudaria o DTO, a seção 4
dos requisitos, o front e os testes que já chamam essas rotas.

## D83: comentar não confere a versão do chamado

**22/12/2026, decidida.** RN-06 e RNF-10. Completa a D82. O comentário grava só a própria linha, sem ler nem mudar a versão do
chamado.

**Por quê:** o RNF-10 fala de atendentes que alteram o chamado, e um comentário não desfaz a mudança de ninguém.

**Custo aceito:** se alguém fecha o chamado no mesmo instante, o comentário pode entrar num chamado Fechado. **Descartada:** comentar
também mudar a versão, em que dois comentários simultâneos, ou um comentário e uma ação, receberiam 409 sem que ninguém tivesse
errado.

## D84: no 409, a tela do chamado mostra a mensagem e busca de novo

**22/12/2026, decidida.** RF-07 e RNF-10. Ao assumir ou mudar o status, o 409 é tratado como o 422: a mensagem da API aparece, e o
chamado é buscado de novo, sem perder um comentário começado.

**Por quê:** nos dois casos outra pessoa mudou o chamado antes, e os botões da tela são os do status antigo.

**Custo aceito:** quem quiser a mesma ação precisa clicar de novo. **Descartada:** só a mensagem, sem mudar o front, mas com os botões
errados até recarregar a página.

## D85: ao alterar um perfil, a API confere no banco se quem pede ainda é Admin

**22/12/2026, decidida.** RN-09 e RF-11. Completa a D8. Só nessa rota, além do perfil do token, o caso de uso lê o do banco. Quem já
não é Admin recebe 403.

**Por quê:** o token de um Admin rebaixado vale por até 2 horas. Nesse tempo, ele poderia rebaixar quem o rebaixou, e o sistema ficaria
sem Admin, o que a RN-09 diz que nunca acontece.

**Custo aceito:** uma consulta a mais, numa rota rara. Dois Admins que se rebaixem no mesmo instante ainda passam, e a lista de
usuários continua visível ao rebaixado até o token vencer. **Descartadas:** recusar a mudança que deixaria zero Admins, uma regra nova
que ainda deixaria o rebaixado alterar os outros perfis; e aceitar o risco, que só se conserta direto no banco.

## D86: a lista de usuários vem inteira, por nome

**22/12/2026, decidida.** RF-11. `GET /api/usuarios` devolve todos, ordenados por nome, com o Id no desempate, sem paginação nem
filtro.

**Por quê:** é o que o RF-11 pede, com menos código na API e na tela.

**Custo aceito:** o cadastro é público, e com milhares de pessoas a resposta fica grande. **Descartada:** a paginação da lista de
chamados, com parâmetros novos na seção 4 dos requisitos, a página na URL e mais testes.

## D87: o perfil só muda ao clicar em Salvar

**22/12/2026, decidida.** RF-11. Em `/usuarios`, cada linha tem um seletor de perfil e um botão Salvar.

**Por quê:** um engano no seletor não muda a permissão de ninguém.

**Custo aceito:** um clique a mais, e um comportamento diferente do dos filtros da lista, que valem assim que mudam. **Descartada:**
gravar ao mudar o seletor.

## D88: pedir o perfil que a pessoa já tem devolve 204

**22/12/2026, decidida.** RF-11. A API responde 204 e não muda nada. Alterar o próprio perfil continua 422, mesmo com o perfil igual.

**Por quê:** o resultado pedido já é o atual, e repetir a requisição não vira erro.

**Custo aceito:** é diferente da RN-03, que recusa mudar o chamado para o mesmo status. **Descartada:** 422, com uma regra e uma
mensagem a mais na RN-09.

## D89: o atendente que vira Cliente continua responsável pelos seus chamados

**22/12/2026, decidida.** RN-04 e RN-09. Alterar o perfil não mexe em chamado nenhum. Outro atendente pode assumir (RN-04).

**Por quê:** nenhum requisito pede a troca, e o histórico de quem atendeu fica como estava.

**Custo aceito:** até alguém assumir, o chamado mostra um responsável que não atende mais, e ele só o vê se for também o solicitante
(RN-07). **Descartada:** recusar a mudança enquanto houver chamado em andamento com a pessoa, que obrigaria a redistribuir antes e a
consultar chamados ao mudar o perfil.

## D90: o detalhe do chamado recarrega quando outra pessoa entra em outra aba

**22/12/2026, decidida.** RN-07 e RF-05. Estende a D70 ao detalhe. Quando a sessão passa a ser de outra pessoa, a tela busca o chamado
de novo, com o token dela. Se ela não puder vê-lo, aparece `Chamado não encontrado.`, como ao abrir o endereço.

**Por quê:** a tela continuava com o chamado da pessoa anterior debaixo do nome de outra, até alguém recarregar a página.

**Custo aceito:** o composable do detalhe passa a acompanhar também a sessão, e o comentário começado pela pessoa anterior se perde.
**Descartada:** deixar como está, sem código a mais, mas mostrando a um Cliente um chamado que a API não lhe daria.

## D91: o painel se atualiza quando outra pessoa entra em outra aba

**22/12/2026, decidida.** RF-09. Completa a D67 e a D70. Com o painel aberto, se quem entrou é atendente, a tela busca os números de
novo. Se é Cliente, vai a `/tickets`, como ao abrir o painel.

**Por quê:** a guarda do router só age ao trocar de tela, e o painel ficava aberto para quem não pode vê-lo.

**Custo aceito:** o composable do painel passa a acompanhar a sessão, e o destino do Cliente fica em dois lugares, na guarda e aqui.
**Descartada:** deixar como está até recarregar a página.

## D92: a tela de usuários se atualiza quando outra pessoa entra em outra aba

**22/12/2026, decidida.** RF-11. Segue a D91. Com `/usuarios` aberta, se quem entrou é Admin, a tela busca a lista de novo. Se não é,
vai a `/tickets`, como ao abrir a tela.

**Por quê:** sem isso, os e-mails de todos continuariam visíveis para quem não pode vê-los, até alguém recarregar a página.

**Custo aceito:** o composable da tela acompanha também a sessão, e o destino de quem não é Admin fica em dois lugares, na guarda e
aqui. **Descartada:** só buscar ao abrir a tela.

## D93: visual minimalista, com uma ação principal por tela

**22/12/2026, decidida.** RNF-18. Continua a D66: CSS próprio, sem biblioteca nem fonte baixada. As linhas que separam blocos ficam
claras, a lista fica mais densa, e cada tela tem no máximo um botão cheio, em azul. Os outros são discretos. O vermelho continua só para
o atraso e os erros, sempre com texto (RF-04).

No detalhe, a ação principal depende do status: Assumir no Aberto, Resolver no Em atendimento, Retomar atendimento no Aguardando cliente
e Fechar no Resolvido. As ações possíveis e a ordem delas não mudam (RF-07).

**Por quê:** quem atende passa o dia lendo a lista. Com bordas escuras em tudo e todos os botões iguais, nada se destaca.

**Custo aceito:** quase todos os estilos mudam, e as imagens do `README.md` precisam ser refeitas. **Descartada:** o verde como cor
principal, que combina com o agronegócio, mas costuma ser lido como "resolvido" num sistema de status.

## D94: o menu continua no topo

**22/12/2026, decidida.** O cabeçalho ganha o nome DeskFlow e marca a tela atual.

**Por quê:** são dois ou três itens, e a tabela de chamados, com até sete colunas, precisa da largura.

**Custo aceito:** se o menu crescer muito, a escolha precisa ser revista. **Descartada:** o menu lateral, comum nesse tipo de sistema, mas
que tiraria largura da lista e pediria outro desenho no celular.

## D95: só o tema claro

**22/12/2026, decidida.** O front não tem tema escuro.

**Por quê:** nenhum requisito pede, e ele dobraria a conferência de contraste em cada tela.

**Custo aceito:** quem usa o sistema operacional no escuro vê o DeskFlow claro. As cores já ficam em variáveis (D66), e um segundo tema
continua possível. **Descartada:** seguir a preferência do sistema operacional.

## D96: cada número do painel abre a lista filtrada

**22/12/2026, decidida.** RF-09. Clicar num status abre `/tickets` com aquele filtro, e clicar em Atrasados, com "Somente atrasados". O
número zero também é um link.

**Por quê:** quem vê quatro atrasados quer saber quais são. Os filtros já ficam na URL (D65), então basta um link.

**Custo aceito:** é comportamento novo, com um critério a mais no RF-09. Entre abrir o painel e clicar, alguém pode mudar um chamado, e a
lista não bater com o número. **Descartada:** o painel só com os números.

## D97: o visual é a Entrega 11, depois das Melhorias

**22/12/2026, decidida.** O novo visual fica numa entrega própria, depois da Entrega 10.

**Por quê:** a tela de usuários, da Entrega 10, já existe quando o visual mudar, e cada tela é ajustada uma vez só.

**Custo aceito:** o visual atual dura mais. **Descartada:** fazê-lo antes da gestão de perfis, com resultado mais cedo, mas com uma tela
a mais para conferir depois.

## D98: a medida de boa prática nas telas é a WCAG 2.2, nível AA

**22/12/2026, decidida.** RNF-26. O contraste, o teclado, o foco, os erros de formulário e os avisos seguem a WCAG 2.2, no nível AA. O
título da aba diz em que tela a pessoa está.

**Por quê:** "boa prática" sem uma referência não se confere. A WCAG diz o que medir, e o que ajuda quem usa leitor de tela ou teclado
também ajuda quem atende o dia todo.

**Custo aceito:** mais atributos no HTML e uma conferência à mão, porque os testes não medem contraste nem largura. **Descartada:** uma
biblioteca de componentes que já trouxesse parte disso, pelo motivo da D66.

## D99: fechar um chamado pede confirmação

**22/12/2026, decidida.** RN-03 e RF-07. Clicar em Fechar abre uma janela, com o `<dialog>` do HTML, que avisa que o chamado não poderá
ser reaberto. Só a confirmação chama a API. As outras ações continuam com um clique.

**Por quê:** Fechado é o estado final, e um clique errado só se resolve abrindo outro chamado.

**Custo aceito:** um clique a mais e um componente novo. A API não confere a confirmação, que é só da tela. **Descartadas:** só tirar o
destaque do botão, em que o engano ainda fecharia de vez; e pedir confirmação em todas as ações, que a pessoa passaria a aceitar sem ler.

## D100: limpar filtros e voltar à lista como ela estava

**22/12/2026, decidida.** RF-04 e RF-05. Um botão tira a busca e os filtros de uma vez, e aparece só quando há algum ativo. No detalhe, um
link volta à lista com os filtros e a página de antes. Quem chegou por outro caminho vai à lista sem filtros.

**Por quê:** a lista vazia não dizia como sair dela, e só o Voltar do navegador guardava os filtros.

**Custo aceito:** o link depende do histórico do Vue Router e, num chamado aberto em outra aba, não tem filtros para recuperar.
**Descartada:** guardar os filtros no navegador, que faria a lista abrir filtrada sem a pessoa pedir.

## D101: o formulário mostra os limites antes do erro

**22/12/2026, decidida.** RF-01 e RF-03. Uma dica abaixo do rótulo diz o tamanho aceito do título e, no cadastro, o da senha. Quem valida
continua sendo só a API.

**Por quê:** a pessoa só descobria o limite depois de errar.

**Custo aceito:** os números passam a existir também no front, como texto, e mudar um limite pede mudar a dica. **Descartada:** validar no
front, que repetiria a regra e as mensagens da API.

## D102: quem altera o usuário carrega o hash junto

**22/12/2026, decidida.** RNF-08 e RF-11. Alterar o perfil carrega o `Usuario` inteiro, com o hash, para chamar
`Usuario.AlterarPerfil`. O RNF-08 passa a dizer que nenhuma consulta de leitura traz o hash fora do login. Para alterar o usuário, ele
pode vir junto, e continua fora do log e da resposta (RNF-13).

**Por quê:** a regra de não alterar o próprio perfil fica no domínio (RNF-02), e o EF Core só entrega a entidade completa.

**Custo aceito:** o hash passa pela memória da API nessa rota, que é rara. **Descartadas:** separar o hash do `Usuario`, que mudaria o
mapeamento, o login, o cadastro e a carga; e gravar só a coluna do perfil, que não passaria pelo domínio.

## D103: a lista e o detalhe recarregam também quando muda só o perfil

**22/12/2026, decidida.** RN-07 e RF-11. Completa a D70 e a D90. Quando a mesma pessoa entra de novo em outra aba com outro perfil, a lista
e o detalhe buscam os dados de novo, com o token novo, como já fazem quando a pessoa é outra.

**Por quê:** com a gestão de perfis, um atendente pode voltar como Cliente. Como o Id não muda, a tela continuava com o chamado de outra
pessoa até alguém recarregar a página. O painel e a tela de usuários já tratam esse caso.

**Custo aceito:** os dois composables passam a acompanhar também o perfil, e o comentário começado se perde nessa troca. **Descartada:**
deixar como está, sem código a mais, porque a API já respeita o perfil novo em toda chamada, mas com o conteúdo antigo na tela.

## D104: o nome nas telas de acesso só aparece sem sessão

**22/12/2026, decidida.** RF-01 e RF-02. O nome DeskFlow em cima do bloco de login e de cadastro some quando já há sessão.

**Por quê:** quem já entrou também pode abrir essas telas, e aí o cabeçalho mostra o mesmo nome logo acima.

**Custo aceito:** uma condição em cada uma das duas telas. **Descartada:** mostrar sempre, sem condição, mas com o nome repetido.

## D105: depois de uma ação ou de um comentário, o foco volta e o resultado é avisado

**22/12/2026, decidida.** RNF-26, RF-07 e RF-08. No detalhe, quando uma ação termina, o foco vai para o status, que o leitor de tela lê.
Depois de comentar, o foco volta ao campo, e um aviso diz que o comentário foi adicionado. Quem já está em outro campo quando a ação
termina continua nele.

**Por quê:** o botão usado some ou fica desabilitado. O foco se perdia, e quem usa leitor de tela não sabia se a ação tinha funcionado.

**Custo aceito:** a tela do detalhe passa a cuidar do foco também depois das ações, e um aviso a mais aparece ao comentar.
**Descartada:** aceitar a limitação, sem código a mais, mas com o RNF-26 atendido só em parte.

## D106: um ponto de cor ao lado do nome do status

**22/12/2026, decidida.** RNF-26, RF-04 e RF-09. Na lista, no detalhe e no painel, o nome do status continua na cor do texto e ganha um ponto
ao lado: azul vazado no Aberto, azul cheio no Em atendimento, âmbar no Aguardando cliente, verde no Resolvido e cinza no Fechado. O
vermelho continua só para o atraso e os erros (D93).

**Por quê:** ajuda a percorrer a lista com os olhos, e a cor nunca é a única informação, porque o nome está sempre ao lado.

**Custo aceito:** quatro cores a mais no `main.css`, com contraste de 3 para 1 com o fundo a conferir em cada uma. **Descartada:** o
status todo neutro, mais simples, mas em que os cinco só se distinguem lendo.
