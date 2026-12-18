---
description: Convenções do front em Vue 3 e o que toda tela precisa tratar.
paths: ["web/**"]
---

# Front-end

- `<script setup lang="ts">`. Sem Options API.
- Tela em `views/`, peça reutilizável em `components/`, lógica com estado em `composables/`.
- Pinia só para o que várias telas compartilham: hoje, só a sessão. Filtro de lista é do composable.
- Componente não chama Axios: usa as funções de `api/`.
- Os tipos de `types/api.ts` espelham os DTOs. Mudou o DTO, mude o tipo na mesma tarefa.
- Sem `any` e sem `v-html`.

## Toda tela que busca dados (RNF-18)

Carregando, vazio, erro e sucesso. O erro mostra a mensagem do `ProblemDetails`, e o 400 aparece ao lado
do campo.

## Chamado na tela

- Só as ações possíveis no status atual (RF-07).
- Atraso com cor **e** texto (RF-04). Enum nunca aparece cru: `Em atendimento`, não `EmAtendimento`.
- Data no horário local, em `pt-BR`.
- Todo campo com rótulo, e a tela funciona em 375 px.
