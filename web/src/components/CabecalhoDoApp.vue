<script setup lang="ts">
import { useRouter } from 'vue-router'

import { useSessaoStore } from '@/stores/sessao'

const router = useRouter()
const sessao = useSessaoStore()

async function sair() {
  sessao.sair()
  await router.push('/login')
}
</script>

<template>
  <header v-if="sessao.acesso !== null">
    <span>{{ sessao.acesso.nome }}</span>
    <button type="button" @click="sair">Sair</button>
  </header>
</template>

<style scoped>
header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: var(--espaco-medio);
  padding: var(--espaco-pequeno) var(--espaco-medio);
  border-bottom: 1px solid var(--cor-borda);
  background: var(--cor-superficie);
}

/* O nome tem até 100 caracteres e pode vir sem nenhum espaço. Sem a quebra, ele empurraria o botão para fora da tela. */
span {
  overflow-wrap: anywhere;
}
</style>
