---
name: revisar-camadas
description: Confere se uma mudança no back-end respeita as camadas do DeskFlow (Domain, Application, Infrastructure, Api). Use ao terminar tarefa que tocou mais de um projeto em src/.
---

# Revisar camadas

## 1. Confira as referências

```bash
dotnet list src/DeskFlow.Domain/DeskFlow.Domain.csproj reference
dotnet list src/DeskFlow.Domain/DeskFlow.Domain.csproj package
dotnet list src/DeskFlow.Application/DeskFlow.Application.csproj reference
```

`Domain` não tem referência nem pacote. `Application` só referencia `Domain`.

## 2. Procure os desvios comuns

```bash
rg -n "DateTime\.(Now|UtcNow)|DateTimeOffset\.(Now|UtcNow)" src
rg -n "AppDbContext|DeskFlow\.Infrastructure" src/DeskFlow.Api/Controllers
rg -n "\{ get; set; \}" src/DeskFlow.Domain
rg -n "using Dapper|SqlConnection" src -g '!src/DeskFlow.Infrastructure/**'
rg -n "catch" src/DeskFlow.Api/Controllers
```

Todos devem sair vazios. Achou algo, leia o contexto antes de chamar de defeito.

## 3. Corrija na direção da fronteira

| Sintoma | Certo | Errado |
|---|---|---|
| Controller com regra | Mover para o `Ticket` ou o caso de uso | Criar um "helper" na `Api` |
| `Domain` precisa da hora | Receber `agora` por parâmetro | Injetar serviço na entidade |
| `Application` precisa do Dapper | Interface na `Application`, implementação na `Infrastructure` | Referenciar o Dapper na `Application` |
| Status alterado por fora | Método no `Ticket` | Tornar o setter público |

## 4. Relate

O que passou, o que falhou e o porquê de cada regra. Não aplique a correção: o código é do mantenedor.
