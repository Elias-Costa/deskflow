<script setup lang="ts">
import { computed } from 'vue'

import { textoDaPrioridade, textoDoModulo, textoDoStatus } from '@/textos/chamado'
import type { FiltrosDeTickets, Modulo, Prioridade, StatusTicket } from '@/types/api'

const props = defineProps<{
  filtros: FiltrosDeTickets
  temFiltroAtivo: boolean
}>()

const emit = defineEmits<{
  mudar: [filtros: FiltrosDeTickets]
  limpar: []
}>()

// Os campos não guardam cópia do valor: leem a prop e pedem a mudança a quem a passou. Com uma cópia, o Voltar do navegador
// mudaria a lista e deixaria os campos com o filtro antigo.
const status = computed<StatusTicket | ''>({
  get: () => props.filtros.status ?? '',
  set: (valor) => emit('mudar', { ...props.filtros, status: valor === '' ? undefined : valor }),
})

const prioridade = computed<Prioridade | ''>({
  get: () => props.filtros.prioridade ?? '',
  set: (valor) => emit('mudar', { ...props.filtros, prioridade: valor === '' ? undefined : valor }),
})

const modulo = computed<Modulo | ''>({
  get: () => props.filtros.modulo ?? '',
  set: (valor) => emit('mudar', { ...props.filtros, modulo: valor === '' ? undefined : valor }),
})

const somenteAtrasados = computed<boolean>({
  get: () => props.filtros.somenteAtrasados,
  set: (valor) => emit('mudar', { ...props.filtros, somenteAtrasados: valor }),
})
</script>

<template>
  <div class="filtros compacto" role="group" aria-label="Filtros">
    <div class="campo">
      <label for="status">Status</label>
      <select id="status" v-model="status">
        <option value="">Todos</option>
        <option v-for="(texto, valor) in textoDoStatus" :key="valor" :value="valor">{{ texto }}</option>
      </select>
    </div>

    <div class="campo">
      <label for="prioridade">Prioridade</label>
      <select id="prioridade" v-model="prioridade">
        <option value="">Todas</option>
        <option v-for="(texto, valor) in textoDaPrioridade" :key="valor" :value="valor">{{ texto }}</option>
      </select>
    </div>

    <div class="campo">
      <label for="modulo">Módulo</label>
      <select id="modulo" v-model="modulo">
        <option value="">Todos</option>
        <option v-for="(texto, valor) in textoDoModulo" :key="valor" :value="valor">{{ texto }}</option>
      </select>
    </div>

    <div class="marcacao">
      <input id="somenteAtrasados" v-model="somenteAtrasados" type="checkbox" />
      <label for="somenteAtrasados">Somente atrasados</label>
    </div>

    <button v-if="temFiltroAtivo" type="button" class="limpar sem-borda" @click="emit('limpar')">Limpar filtros</button>
  </div>
</template>

<style scoped>
.filtros {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  gap: 0.75rem var(--espaco-medio);
}

/* Os três dividem a linha e, quando não cabem com esta largura, passam para a de baixo. O limite evita um seletor comprido demais
   para o que está escrito nele. */
.campo {
  flex: 1 1 11rem;
  max-width: 15rem;
}

/* A altura é a do campo ao lado, que tem o rótulo em cima: assim a marcação fica no meio dele. */
.marcacao {
  display: flex;
  align-items: center;
  gap: var(--espaco-pequeno);
  min-height: var(--altura-do-controle);
}

.limpar {
  margin-left: auto;
}

/* Na tela estreita, os três ficam um embaixo do outro, e o limite deixaria um vão à direita. */
@media (max-width: 30rem) {
  .campo {
    max-width: none;
  }
}
</style>
