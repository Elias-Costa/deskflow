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
    <span class="marca">DeskFlow</span>

    <nav aria-label="Menu">
      <RouterLink to="/tickets" :aria-current="marcaDeAtual('/tickets')">Chamados</RouterLink>
      <!-- Esconder o item não protege os dados: quem recusa o perfil errado é a API. -->
      <RouterLink v-if="sessao.ehAtendente" to="/painel" :aria-current="marcaDeAtual('/painel')">Painel</RouterLink>
      <RouterLink v-if="sessao.ehAdmin" to="/usuarios" :aria-current="marcaDeAtual('/usuarios')">Usuários</RouterLink>
    </nav>

    <div class="pessoa">
      <span class="nome">{{ sessao.acesso.nome }}</span>
      <button type="button" class="sem-borda" @click="sair">Sair</button>
    </div>
  </header>
</template>

<style scoped>
/* Com o wrap, um nome comprido desce com o botão para a linha de baixo, em vez de ser espremido ao lado do menu. O respiro dos
   lados cresce com a tela para que o cabeçalho comece e termine junto com o conteúdo dela. */
header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  column-gap: var(--espaco-largo);
  padding: 0 max(var(--espaco-medio), calc((100% - var(--largura-da-tela)) / 2 + var(--espaco-medio)));
  border-bottom: 1px solid var(--cor-borda);
  background: var(--cor-superficie);
}

/* Com o texto ampliado, os itens passam para a linha de baixo em vez de sair da tela. */
nav {
  display: flex;
  flex-wrap: wrap;
  column-gap: 1.25rem;
}

/* A borda existe em todos os itens, para que o texto do atual não fique em outra altura. A de cima só equilibra a de baixo. */
nav a {
  padding: 0.875rem 0;
  border-block: 2px solid transparent;
  color: var(--cor-texto-secundario);
  font-size: var(--texto-pequeno);
  font-weight: 600;
  text-decoration: none;
  transition: color 120ms;
}

nav a:hover {
  color: var(--cor-texto);
}

/* O traço marca o item atual também para quem não distingue as cores. */
nav a[aria-current='page'] {
  border-bottom-color: var(--cor-principal);
  color: var(--cor-texto);
}

.pessoa {
  display: flex;
  align-items: center;
  gap: var(--espaco-pequeno);
  margin-left: auto;
  font-size: var(--texto-pequeno);
}

/* O nome tem até 100 caracteres e pode vir sem nenhum espaço. Sem a quebra, ele empurraria o botão para fora da tela. */
.nome {
  overflow-wrap: anywhere;
}

/* O botão não tem borda. Sem compensar o respiro dele, o texto terminaria antes da margem do conteúdo. */
.pessoa button {
  margin-right: -0.75rem;
  padding-inline: 0.75rem;
}
</style>
