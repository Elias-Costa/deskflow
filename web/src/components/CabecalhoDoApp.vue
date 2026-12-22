<script setup lang="ts">
import { RouterLink, useRouter } from 'vue-router'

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
    <nav aria-label="Menu">
      <RouterLink to="/tickets">Chamados</RouterLink>
      <!-- Esconder o item não protege os dados: quem recusa o perfil errado é a API. -->
      <RouterLink v-if="sessao.ehAtendente" to="/painel">Painel</RouterLink>
      <RouterLink v-if="sessao.ehAdmin" to="/usuarios">Usuários</RouterLink>
    </nav>

    <div class="pessoa">
      <span>{{ sessao.acesso.nome }}</span>
      <button type="button" @click="sair">Sair</button>
    </div>
  </header>
</template>

<style scoped>
/* Com o wrap, um nome comprido desce com o botão para a linha de baixo, em vez de ser espremido ao lado do menu. */
header {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: var(--espaco-pequeno) var(--espaco-medio);
  padding: var(--espaco-pequeno) var(--espaco-medio);
  border-bottom: 1px solid var(--cor-borda);
  background: var(--cor-superficie);
}

nav,
.pessoa {
  display: flex;
  align-items: center;
  gap: var(--espaco-medio);
}

/* O nome tem até 100 caracteres e pode vir sem nenhum espaço. Sem a quebra, ele empurraria o botão para fora da tela. */
span {
  overflow-wrap: anywhere;
}
</style>
