# DeskFlow

Sistema de chamados (help desk) com prazo de atendimento por prioridade: uma API em .NET 10 e um front em Vue 3.

[![CI](https://github.com/Elias-Costa/deskflow/actions/workflows/ci.yml/badge.svg)](https://github.com/Elias-Costa/deskflow/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![C# 14](https://img.shields.io/badge/C%23-14-239120)
![EF Core 10](https://img.shields.io/badge/EF%20Core-10-512BD4?logo=dotnet&logoColor=white)
![Dapper 2.1](https://img.shields.io/badge/Dapper-2.1-0F766E)
![SQL Server 2022](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjZmZmIiBzdHJva2Utd2lkdGg9IjIiPjxlbGxpcHNlIGN4PSIxMiIgY3k9IjUiIHJ4PSI4IiByeT0iMyIvPjxwYXRoIGQ9Ik00IDV2MTRjMCA0IDE2IDQgMTYgMFY1TTQgMTJjMCA0IDE2IDQgMTYgMCIvPjwvc3ZnPg%3D%3D)
![Vue 3](https://img.shields.io/badge/Vue-3-4FC08D?logo=vuedotjs&logoColor=white)
![TypeScript 6](https://img.shields.io/badge/TypeScript-6-3178C6?logo=typescript&logoColor=white)

## O cenário

Quando pedidos de suporte chegam por e-mail e conversa, ninguém sabe quem está cuidando de quê nem o que está atrasado. O
DeskFlow reúne os pedidos em **chamados**: o cliente abre e acompanha os seus, e a equipe assume, resolve e enxerga o que passou
do prazo.

O exemplo é o suporte de uma empresa que vende um sistema de gestão para o agronegócio. Quem abre os chamados são os usuários
desse sistema, em revendas de insumos, cooperativas e fazendas.

## O que o sistema faz

| Perfil | O que pode fazer |
|---|---|
| **Cliente** | Cadastrar-se, abrir chamados, ver os próprios e comentar neles |
| **Agente** | O mesmo em todos os chamados, além de assumir, mudar o status e ver o painel |
| **Admin** | O mesmo que o Agente, além de ver os usuários e alterar o perfil dos outros |

- **Prazo pela prioridade**, em horas corridas desde a abertura: Crítica, 4; Alta, 8; Média, 24; Baixa, 72.
- **Atraso visível:** o chamado que passa do prazo sem ser resolvido nem fechado é destacado com cor e texto.
- **Fluxo de status controlado:** só as mudanças previstas são aceitas, e nenhum chamado fica em atendimento sem responsável.
- **Lista** com filtros por status, prioridade, módulo e atraso, busca no título e na descrição e paginação feita no banco.
- **Visibilidade:** para o cliente, o chamado de outra pessoa recebe a mesma resposta de um que não existe.

As regras completas estão nos [requisitos](docs/requisitos.md), e o andamento, no [roteiro](docs/roteiro.md).

## As telas

**A lista, vista por um atendente**

![Lista de chamados com busca, filtros e o selo Atrasado em vermelho](docs/imagens/lista.png)

**O detalhe, com as ações possíveis no status atual**

![Detalhe de um chamado crítico atrasado, com os botões Aguardar cliente e Resolver e os comentários](docs/imagens/detalhe.png)

**O painel, só para atendentes**

![Painel com a quantidade de chamados em cada status e o total de atrasados](docs/imagens/painel.png)

**A abertura de um chamado, vista por um cliente**

![Formulário com título, descrição, módulo e prioridade](docs/imagens/abrir-chamado.png)

## Arquitetura

```mermaid
flowchart TB
    Web["<b>Front</b><br/>Vue 3 e TypeScript"]

    subgraph Back["API em .NET 10"]
        Api["<b>Api</b><br/>controllers e autenticação"]
        Infra["<b>Infrastructure</b><br/>EF Core, Dapper,<br/>token e hash"]
        App["<b>Application</b><br/>casos de uso e interfaces"]
        Domain["<b>Domain</b><br/>regras do chamado"]
    end

    Banco[("SQL Server 2022")]

    Web -->|"HTTP + JWT"| Back
    Api --> Infra
    Api --> App
    Infra -->|"implementa as interfaces"| App
    App --> Domain
    Infra -.->|"SQL"| Banco
```

A API tem quatro projetos, e as dependências apontam para dentro: `Api` → `Infrastructure` → `Application` → `Domain`.

| Projeto | O que guarda |
|---|---|
| `DeskFlow.Domain` | As regras do chamado, sem depender de nenhum outro projeto nem pacote |
| `DeskFlow.Application` | Os casos de uso e as interfaces |
| `DeskFlow.Infrastructure` | EF Core, Dapper, token e hash da senha |
| `DeskFlow.Api` | Controllers, que só traduzem HTTP |

As principais decisões:

- **Regra no domínio:** o status só muda por métodos do `Ticket`, e por isso nenhum caminho da API pula uma regra.
- **Sem repositórios, MediatR nem AutoMapper** (D10): o `DbContext` já é Repository e Unit of Work. O custo é a `Application`
  depender do EF Core.
- **EF Core para gravar e Dapper no painel** (D72): os números saem de uma consulta agregada só, em SQL.
- **Evento depois de salvar** (D55): resolver um chamado dispara um convite para a pesquisa de satisfação, por enquanto só no log.
  Se ele falha, a resolução continua valendo.
- **Testes com SQL Server de verdade** (D36): cada teste de integração tem o seu banco, num contêiner. São mais lentos, mas
  exercitam as migrations e o SQL reais.
- **Token no `localStorage`** (D59): simples, mas exposto a ataques XSS. Um cookie `HttpOnly` seria mais seguro.

O porquê, o custo aceito e a alternativa descartada de cada uma estão em [decisoes.md](docs/decisoes.md).

## Como rodar

Você precisa do Git e do Docker com o Compose, com as portas 1433, 5173 e 5280 livres.

1. Clone o projeto e entre na pasta:

   ```sh
   git clone https://github.com/Elias-Costa/deskflow.git
   cd deskflow
   ```

2. Crie o `.env` a partir do exemplo:

   ```sh
   cp .env.example .env
   ```

3. Preencha os dois valores no `.env`:

   | Variável | O que é | Exigência |
   |---|---|---|
   | `MSSQL_SA_PASSWORD` | Senha do SQL Server | Pelo menos 8 caracteres e três tipos entre maiúscula, minúscula, número e símbolo. Não use `;`, `$`, `#` nem aspas |
   | `JWT_CHAVE` | Chave que assina o token de login | Pelo menos 32 caracteres. Vale a mesma restrição de símbolos |

4. Suba o banco, a API e o front:

   ```sh
   docker compose up --build
   ```

   A primeira vez demora mais, porque baixa as imagens. A API espera o banco ficar pronto e então cria as tabelas e os exemplos.

5. Abra <http://localhost:5173> e entre com um dos usuários de exemplo. A senha dos três é `Exemplo@123`:

   | E-mail | Perfil |
   |---|---|
   | `bruno@empresa.com` | Cliente |
   | `ana@empresa.com` | Agente |
   | `carla@empresa.com` | Admin |

   Use `localhost`, e não `127.0.0.1`: a API só aceita chamadas do primeiro.

A documentação da API fica em <http://localhost:5280/scalar/v1>.

Para parar, `Ctrl+C` e `docker compose down`. Os dados ficam guardados; `docker compose down -v` também os apaga. A senha do banco
é a da primeira subida: para trocá-la no `.env`, apague os dados antes.

> **Só para a sua máquina.** O Compose é uma demonstração local: a API roda em modo de desenvolvimento, e a senha dos exemplos é
> pública. Por isso as portas só respondem em `127.0.0.1`. Não o use para publicar o sistema.

### Sem o Compose para a API e o front

Precisa também do SDK do .NET 10 e do Node 24. O banco continua no Docker, e o `.env` preenchido continua necessário. Se o Compose
completo estiver no ar, pare-o antes, porque as portas são as mesmas.

1. Suba só o banco e espere o `docker compose ps` mostrar `healthy`:

   ```sh
   docker compose up -d db
   ```

2. Guarde a connection string, com a senha que está no `.env`, e a chave do token nos user-secrets, fora do repositório:

   ```sh
   dotnet user-secrets set "ConnectionStrings:Default" "Server=127.0.0.1;Database=DeskFlow;User Id=sa;Password=sua-senha-aqui;TrustServerCertificate=True" --project src/DeskFlow.Api
   dotnet user-secrets set "Jwt:Chave" "sua-chave-aqui-com-pelo-menos-32-caracteres" --project src/DeskFlow.Api
   ```

   Aqui o servidor é `127.0.0.1`, e não `localhost`: a porta do banco só é publicada nesse endereço.

3. Rode a API, em `http://localhost:5280`:

   ```sh
   dotnet run --project src/DeskFlow.Api
   ```

4. Em outro terminal, rode o front, em `http://localhost:5173`:

   ```sh
   cd web
   npm ci
   npm run dev
   ```

### Testes

Na raiz, os do back. Os de integração sobem um SQL Server próprio e precisam do Docker aberto:

```sh
dotnet test
```

Em `web/`, depois do `npm ci`, os do front e a checagem de tipos:

```sh
npm run test:unit -- --run
npm run type-check
```
