# DeskFlow

Sistema de chamados (help desk) com prazo por prioridade. API em .NET 10 com SQL Server e front em
Vue 3.

**Estado atual:** está no [roteiro](docs/roteiro.md). Comece por lá, não por memória de sessão
anterior.

## Quem escreve o código

**O código de `src/`, `tests/` e `web/` é escrito pelo mantenedor** (D2). O seu papel é explicar e revisar.

- Só escreva nessas pastas quando a mensagem pedir aquele código, e só o que foi pedido.
- Ao revisar, aponte arquivo e linha, o requisito e o porquê. Não reescreva o arquivo.
- `docs/` e `.claude/` podem ser editados direto quando ele pedir.

## Documentação

Leia sob demanda, por trecho. Nada aqui é importado, para não custar contexto em toda sessão.

| Documento | Leia quando |
|---|---|
| [roteiro](docs/roteiro.md) | **Sempre, ao começar**: qual é a entrega atual, o que não faz parte dela e como fechá-la |
| [decisões](docs/decisoes.md) | **Antes de decidir qualquer coisa**: o que já foi decidido, o que é provisório |
| [requisitos](docs/requisitos.md) | Regra de negócio, rota, tela ou requisito de qualquer entrega |

Cite requisitos pelo ID (`RN-03`, `RF-07`, `RNF-06`).

## Stack fixada

.NET 10, C# 14, ASP.NET Core com controllers, EF Core 10, Dapper só no painel, SQL Server 2022, xUnit,
Testcontainers, Vue 3 com `<script setup>` e TypeScript, Pinia, Vue Router, Axios, Vite e Vitest.

Não proponha: MediatR ou AutoMapper (D10), repositório genérico, banco em memória do EF Core em teste
de integração, Minimal APIs, microsserviços, fila ou cache.

## Comandos

Valem a partir da entrega que cria cada parte.

- Testes do back: `dotnet test`. Só o domínio: `dotnet test tests/DeskFlow.UnitTests`
- API: `dotnet run --project src/DeskFlow.Api`, em `http://localhost:5280/scalar/v1`
- Banco: `docker compose up -d db`
- Migration: `dotnet ef migrations add <Nome> -p src/DeskFlow.Infrastructure -s src/DeskFlow.Api -o Persistence/Migrations`
- Front, em `web/`: `npm run dev`, `npm run test:unit -- --run`, `npm run type-check`, `npm run build`
- Hooks: `node --test .claude/hooks/*.test.mjs`

Teste de integração precisa do Docker aberto. Sem ele, a falha é do ambiente, não do código: confira com
`docker info --format "{{.ServerVersion}}"`. Num pipe, confira o código de saída do `dotnet`, não o do
último comando.

## Git

**Nunca commite, nunca faça push e não faça nenhuma outra escrita no git ou no GitHub.** Isso é sempre
do mantenedor, mesmo com tudo verde. Leitura (`status`, `diff`, `log`, `show`) é livre. Um hook barra o resto.

Ao terminar algo commitável, sugira uma mensagem de uma linha: `tipo(escopo): descrição curta`, em
português, minúscula depois dos dois-pontos, sem corpo e sem trailer de coautoria.

| Tipo | Quando |
|---|---|
| `feat` | comportamento novo que o usuário percebe |
| `fix` | correção de defeito |
| `docs` | só documentação |
| `test` | só teste |
| `refactor` | muda a forma sem mudar o comportamento |
| `chore` | manutenção que não é nenhuma das outras |
| `build` | dependência, projeto, Docker, CI |

O escopo é opcional: `tickets`, `acesso`, `painel`, `usuarios` ou `web`.

## Modo de plano

**Plan mode é o padrão** para o que toca mais de uma camada (`Domain`, `Application`,
`Infrastructure`, `Api`, `web`) ou o esquema do banco. O plano diz quais arquivos mudam, em que camada
e como saber que terminou. Para o que o mantenedor vai escrever, o plano é uma sequência de passos
pequenos que ele executa.

## Regra de ouro

**Não invente regra de negócio, decisão de arquitetura ou requisito que não esteja documentado.**

Faltou uma decisão? Pare antes de implementar. Procure nos requisitos e em
[decisoes.md](docs/decisoes.md). Não achou, descreva as opções com o custo de cada uma e **pergunte**.
Registre a resposta, com o porquê. Vale mesmo quando parece óbvio.

## Regras inegociáveis

1. **Regra de negócio fica no domínio** (RNF-02). Controller só traduz HTTP.
2. **As dependências apontam para dentro** (RNF-01): `Domain` não referencia projeto nem pacote.
3. **O status só muda por método do `Ticket`**, e comentário só nasce por `ticket.Comentar` (RN-03, RN-06).
4. **Cliente só vê o que é dele** (RN-07). O usuário vem sempre do token, nunca da requisição.
5. **O relógio é injetado** (RNF-03): nada de `DateTime.Now` nem `DateTime.UtcNow`.
6. **Migration commitada é imutável.** Correção é migration nova.
7. **Segredo fora do repositório** (RNF-15) e **SQL sempre com parâmetro** (RNF-07).

O detalhe está em `.claude/rules/`, que carrega sozinho ao mexer nos arquivos de cada regra.

## Linguagem

Código, colunas e conversa usam os termos da seção 1.2 dos requisitos, em português: chamado (`Ticket`),
solicitante, responsável, assumir, reabrir, atrasado. Na conversa e nos textos, sem travessão.

## Explícito, não esperto

**Havendo duas formas corretas, escolha a que se defende em uma frase.** Prefira o óbvio verboso ao conciso indireto. Uma abstração se justifica com dois usos
reais, não com um previsto. Comentário explica o porquê, nunca o quê.
