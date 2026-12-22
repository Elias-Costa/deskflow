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
    <span class="status" :class="status">{{ textoDoStatus[status] }}</span>
    <span v-if="atrasado" class="atraso">Atrasado</span>
  </span>
</template>

<style scoped>
/* Sem o wrap, o status e o atraso lado a lado alargariam uma coluna estreita. */
.selo {
  display: inline-flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--espaco-minimo) 0.625rem;
}

.status,
.atraso {
  white-space: nowrap;
}

/* O nome do status fica na cor do texto para que o único destaque forte da linha seja o do atraso. */
.status {
  display: inline-flex;
  align-items: center;
  gap: var(--espaco-pequeno);
}

/* Sem o flex none, o ponto viraria uma elipse quando falta largura. */
.status::before {
  flex: none;
  width: 0.5rem;
  height: 0.5rem;
  border: 2px solid var(--cor-do-ponto);
  border-radius: 50%;
  background: var(--cor-do-ponto);
  content: '';
}

/* Vazado, porque ninguém começou a atender. */
.Aberto {
  --cor-do-ponto: var(--cor-status-ativo);
}

.Aberto::before {
  background: transparent;
}

.EmAtendimento {
  --cor-do-ponto: var(--cor-status-ativo);
}

.AguardandoCliente {
  --cor-do-ponto: var(--cor-status-em-espera);
}

.Resolvido {
  --cor-do-ponto: var(--cor-status-resolvido);
}

.Fechado {
  --cor-do-ponto: var(--cor-status-encerrado);
}

.atraso {
  padding: 0 var(--espaco-pequeno);
  border-radius: 1rem;
  background: var(--cor-atraso-fundo);
  color: var(--cor-atraso);
  font-size: 0.8125rem;
  font-weight: 600;
}
</style>
