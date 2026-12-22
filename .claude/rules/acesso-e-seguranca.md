---
description: Quem pode ver e fazer o quê, de onde vem a identidade e o que nunca sai na resposta.
paths: ["src/DeskFlow.Api/**", "src/DeskFlow.Application/**", "src/DeskFlow.Infrastructure/Seguranca/**", "tests/DeskFlow.IntegrationTests/**"]
---

# Acesso e segurança

## De onde vem a identidade

Do token, por `IUsuarioAtual`. Nunca do corpo, da rota ou de cabeçalho solto. Um `solicitanteId` no
DTO de abertura é falha: qualquer um abriria chamado em nome de outro.

## Visibilidade (RN-07)

- Toda consulta de chamado passa pelo filtro único de visibilidade. `db.Tickets` direto num caso de uso
  de leitura é suspeito.
- Chamado de outra pessoa responde **404**, igual ao inexistente. 403 confirmaria que ele existe.
- Isso inclui comentar: quem não vê o chamado recebe 404.

## Permissão

- Rota de atendente tem a policy no controller **e** a verificação no caso de uso.
- Rota nova nasce com `[Authorize]`. `[AllowAnonymous]` só no login, no cadastro e no `/health`.
- Esconder o botão na tela não é permissão.

## O que nunca sai

- Hash de senha em DTO, log ou consulta de leitura que não seja a do login (RNF-08, RNF-13). Carregar o `Usuario` para
  alterá-lo traz o hash junto, e isso pode (D102).
- Mensagem diferente para "e-mail não existe" e "senha errada" (RF-02).
- Detalhe técnico no 500.
- Segredo em `appsettings.json` ou no `docker-compose.yml` (RNF-15).

## Teste negativo junto com a funcionalidade

Cliente A cria, cliente B pede e recebe 404. Cliente tenta ação de atendente e recebe 403. Sem esses
testes, a rota não está pronta.
