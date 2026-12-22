<script setup lang="ts">
import { RouterLink, useRoute, useRouter } from 'vue-router'

import { useSessaoStore } from '@/stores/sessao'

const rota = useRoute()
const router = useRouter()
const sessao = useSessaoStore()

async function sair() {
  sessao.sair()
  await router.push('/login')
}

// O RouterLink só marca sozinho o endereço igual ao dele, e o detalhe e a abertura também são Chamados.
function marcaDeAtual(endereco: string) {
  return rota.path === endereco || rota.path.startsWith(`${endereco}/`) ? 'page' : undefined
}
</script>

<template>
  <header v-if="sessao.acesso !== null">
    <span class="sistema">DeskFlow</span>

    <nav aria-label="Menu">
      <RouterLink to="/tickets" :aria-current="marcaDeAtual('/tickets')">Chamados</RouterLink>
      <!-- Esconder o item não protege os dados: quem recusa o perfil errado é a API. -->
      <RouterLink v-if="sessao.ehAtendente" to="/painel" :aria-current="marcaDeAtual('/painel')">Painel</RouterLink>
      <RouterLink v-if="sessao.ehAdmin" to="/usuarios" :aria-current="marcaDeAtual('/usuarios')">Usuários</RouterLink>
    </nav>

    <div class="pessoa">
      <span class="nome">{{ sessao.acesso.nome }}</span>
      <button type="button" @click="sair">Sair</button>
    </div>
  </header>
</template>

<style scoped>
/* Com o wrap, um nome comprido desce com o botão para a linha de baixo, em vez de ser espremido ao lado do menu. */
header {
  display: flex;
  flex-wrap: wrap;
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

.sistema {
  font-weight: 700;
}

/* Com o texto ampliado, os itens passam para a linha de baixo em vez de sair da tela. */
nav {
  flex-wrap: wrap;
}

/* A borda existe em todos os itens, para que o texto do atual não fique em outra altura. */
nav a {
  border-bottom: 2px solid transparent;
  color: var(--cor-texto-secundario);
  text-decoration: none;
}

nav a:hover {
  color: var(--cor-principal-forte);
}

/* O traço marca o item atual também para quem não distingue as cores. */
nav a[aria-current='page'] {
  border-bottom-color: var(--cor-principal);
  color: var(--cor-principal);
  font-weight: 600;
}

.pessoa {
  margin-left: auto;
}

/* O nome tem até 100 caracteres e pode vir sem nenhum espaço. Sem a quebra, ele empurraria o botão para fora da tela. */
.nome {
  overflow-wrap: anywhere;
}
</style>
