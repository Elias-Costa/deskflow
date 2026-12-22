<script setup lang="ts">
import { textoDoStatus } from '@/textos/chamado'
import type { StatusTicket } from '@/types/api'

defineProps<{
  status: StatusTicket
  atrasado: boolean
}>()
</script>

<template>
  <span class="selo">
    <span class="status">{{ textoDoStatus[status] }}</span>
    <span v-if="atrasado" class="atraso">Atrasado</span>
  </span>
</template>

<style scoped>
/* Sem o wrap, o status e o atraso lado a lado alargariam uma coluna estreita. */
.selo {
  display: inline-flex;
  flex-wrap: wrap;
  gap: calc(var(--espaco-pequeno) / 2);
}

.status,
.atraso {
  padding: 0 var(--espaco-pequeno);
  border-radius: var(--raio);
  font-size: var(--texto-pequeno);
  white-space: nowrap;
}

/* O status fica neutro para que a única cor forte da linha seja a do atraso. */
.status {
  background: var(--cor-selo);
}

.atraso {
  background: var(--cor-atraso);
  color: var(--cor-texto-no-atraso);
  font-weight: 600;
}
</style>
