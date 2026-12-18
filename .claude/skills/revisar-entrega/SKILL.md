---
name: revisar-entrega
description: Revisa uma entrega do DeskFlow contra os requisitos e faz 3 perguntas sobre o código. Use quando o mantenedor pedir "revise a entrega N" ou disser que terminou uma entrega.
---

# Revisar entrega

## 1. Descubra o alvo

Leia em `docs/requisitos.md` a linha da entrega (seção 9) e só os requisitos citados nela, e em
`docs/roteiro.md` o que não faz parte.

## 2. Verifique rodando

1. `dotnet build` e `dotnet test`. Com front, `npm run type-check` e `npm run test:unit -- --run`, em `web/`.
2. Tocou `src/`: skill `revisar-camadas`.
3. Criou rota, consulta ou DTO: agente `revisor-de-acesso`.
4. Os comandos de `.claude/rules/comentarios.md`.

Diga o que rodou e a saída. "Parece certo" não vale como verificação.

## 3. Percorra os critérios

Para cada requisito da entrega: **atendido** (com o arquivo e o teste que provam), **parcial** ou
**falta**. Critério sem teste que o prove é parcial.

## 4. Relate

1. Um parágrafo com o que ficou bom, concreto.
2. Até 5 problemas, do mais grave ao menos: arquivo e linha, requisito, por que importa e uma dica.
   Sem código pronto. Detalhe de estilo só se não houver nada maior.
3. O que falta para fechar.

## 5. Três perguntas

Para conferir se a solução foi entendida, e não só escrita. Sobre este código, nunca genéricas: uma de "por quê", uma de "o que acontece se" e uma de "como
você mudaria para". Faça **uma por vez**, espere a resposta e só então comente.

## 6. Feche

Entrega completa: pergunte se pode marcá-la como `PRONTO` no roteiro, e sugira a mensagem de commit.
