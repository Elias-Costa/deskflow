<script setup lang="ts">
defineProps<{
  pagina: number
  totalPaginas: number
}>()

const emit = defineEmits<{
  mudar: [pagina: number]
}>()
</script>

<template>
  <nav aria-label="Paginação">
    <button type="button" :disabled="pagina <= 1" @click="emit('mudar', pagina - 1)">Anterior</button>
    <span>Página {{ pagina }} de {{ totalPaginas }}</span>
    <button type="button" :disabled="pagina >= totalPaginas" @click="emit('mudar', pagina + 1)">Próxima</button>
  </nav>
</template>

<style scoped>
nav {
  display: flex;
  justify-content: center;
  align-items: center;
  gap: var(--espaco-medio);
  margin-top: var(--espaco-largo);
  color: var(--cor-texto-secundario);
  font-size: var(--texto-pequeno);
}
</style>
