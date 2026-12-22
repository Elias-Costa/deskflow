<script setup lang="ts">
import { ref, watch } from 'vue'

import CampoDoFormulario from '@/components/CampoDoFormulario.vue'
import type { FiltrosDeTickets } from '@/types/api'

const props = defineProps<{
  filtros: FiltrosDeTickets
  erros?: string[]
}>()

const emit = defineEmits<{
  mudar: [filtros: FiltrosDeTickets]
}>()

// O campo guarda uma cópia porque o texto digitado só vira busca ao enviar. Até lá, ele é diferente do que está na URL.
const texto = ref(props.filtros.busca ?? '')

// Sem isto, o Voltar do navegador mudaria a lista e deixaria no campo o texto da busca mais nova.
watch(
  () => props.filtros.busca,
  (busca) => {
    texto.value = busca ?? ''
  },
)

function enviar() {
  emit('mudar', { ...props.filtros, busca: texto.value === '' ? undefined : texto.value })
}

// O texto digitado e ainda não enviado não está na URL, e por isso limpá-la não o tiraria do campo.
function esvaziar() {
  texto.value = ''
}

defineExpose({ esvaziar })
</script>

<template>
  <form class="compacto" @submit.prevent="enviar">
    <CampoDoFormulario id="busca" v-slot="{ atributos }" rotulo="Buscar no título e na descrição" :erros="erros">
      <div class="linha">
        <input v-bind="atributos" v-model="texto" type="text" />
        <button type="submit">Buscar</button>
      </div>
    </CampoDoFormulario>
  </form>
</template>

<style scoped>
.linha {
  display: flex;
  gap: var(--espaco-pequeno);
}

input {
  flex: 1;
}
</style>
