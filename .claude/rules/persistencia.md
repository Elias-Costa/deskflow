---
description: EF Core, migrations, consultas e o uso do Dapper no painel.
paths: ["src/DeskFlow.Infrastructure/**", "src/DeskFlow.Application/**/*.cs", "tests/DeskFlow.IntegrationTests/**"]
---

# Persistência

## Migrations

- O esquema muda **só** por migration (RNF-05). Nada de `EnsureCreated`.
- **Migration commitada é imutável.** Um hook barra a edição. Ainda não commitada e com defeito:
  `dotnet ef migrations remove` e gere de novo.
- Leia o SQL antes de aceitar: `dotnet ef migrations script --idempotent`.
- Nome no que muda, em português: `AdicionaVersaoNoTicket`.

## Mapeamento

- Fluent API em `IEntityTypeConfiguration<T>`, nunca atributo do EF no domínio.
- `Status`, `Perfil` e `Modulo` como texto. `Prioridade` como inteiro, porque a lista ordena por ela.
- `Email` por conversão de valor. Lista de eventos com `Ignore`.
- O banco também garante a regra (RNF-11): índice único, chave estrangeira e tamanho máximo.

## Consultas com EF Core

- Leitura com `AsNoTracking` e projeção para DTO. Rastreie só o que vai alterar.
- Nada de consulta dentro de laço. Lista e detalhe usam no máximo 2 comandos SQL (RNF-09): confira no log.
- Paginação com desempate por `Id`.
- Todo método assíncrono recebe e repassa o `CancellationToken`.

## Dapper

- Só no painel (RNF-06), atrás de `IPainelConsulta`. Escrita é sempre EF Core, pelo domínio.
- SQL com parâmetro. Interpolação (`$"..."`) em SQL é defeito, mesmo com valor interno.
- Conexão com `await using`, e o cancelamento vai no `CommandDefinition`.

## Teste

SQL Server real com Testcontainers. O provedor em memória do EF Core não aplica índice único, chave
estrangeira nem `rowversion`, e deixaria passar o que quebra em produção.
