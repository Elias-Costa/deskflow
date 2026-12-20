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
