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
