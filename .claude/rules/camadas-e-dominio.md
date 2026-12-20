---
description: O que cada camada pode conhecer, o agregado Ticket e como os erros viram HTTP.
paths: ["src/**/*.cs", "src/**/*.csproj", "tests/**/*.cs"]
---

# Camadas e domínio

| Projeto | Contém | Pode referenciar |
|---|---|---|
| `DeskFlow.Domain` | Entidades, objetos de valor, eventos, `DomainException` | Nada: nem projeto, nem pacote |
| `DeskFlow.Application` | Casos de uso, DTOs, interfaces (`IAppDbContext`, `IPainelConsulta`) | `Domain` e o pacote do EF Core (D10) |
| `DeskFlow.Infrastructure` | EF Core, migrations, Dapper, JWT, hash | `Application` |
| `DeskFlow.Api` | Controllers, autenticação, tratamento de erros, `Program.cs` | `Application` e `Infrastructure` |

`Infrastructure` aparece na `Api` só no `Program.cs` e na configuração. Controller não recebe
`AppDbContext`.

## Agregado

- `Ticket` é a raiz; `Comentario` é membro. Construtor do `Comentario` é `internal`, e a lista sai
  como `IReadOnlyCollection`.
- Setter público em entidade é defeito: abre caminho que pula a regra.
- Outro agregado é referenciado por Id (`SolicitanteId`), nunca por objeto navegável.
- Não existe `DbSet<Comentario>` em `IAppDbContext`: seria uma porta lateral para comentar chamado fechado.
- Método do domínio que depende do momento recebe `DateTimeOffset agora`.
- Um teste por invariante: tentar violar a regra e esperar `DomainException`.

## Eventos

A entidade registra o evento, e quem publica é a `Infrastructure`, depois de salvar. Falha do tratador
vai para o log e não derruba a operação (RF-10).

## Erros

| Exceção | HTTP |
|---|---|
| Validação do DTO | 400 |
| `LoginIncorretoException` | 401 |
| `DomainException` | 422 |
| `NaoEncontradoException` | 404 |
| `AcessoNegadoException` | 403 |
| `ConflitoException`, `DbUpdateConcurrencyException` | 409 |
| `BadHttpRequestException` com status 413, do servidor | 413 (D28) |
| Qualquer outra | 500, sem detalhe na resposta |

A tradução mora num lugar só, o `GlobalExceptionHandler`. Controller não tem `try/catch`.

## Onde não aplicar

DDD aqui protege invariante real. `Usuario` é simples e fica simples. Se um campo novo no chamado exigir
mexer em mais de quatro arquivos fora migration e teste, é cerimônia demais: pare e reveja.
