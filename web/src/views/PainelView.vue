<script setup lang="ts">
import { RouterLink } from 'vue-router'

import { usePainel } from '@/composables/usePainel'
import { textoDoStatus } from '@/textos/chamado'

const { painel, carregando, mensagem } = usePainel()
</script>

<template>
  <main>
    <h1 tabindex="-1">Painel</h1>

    <p v-if="carregando">Carregando painel...</p>
    <p v-else-if="mensagem" role="alert">{{ mensagem }}</p>

    <dl v-else-if="painel">
      <div v-for="item in painel.porStatus" :key="item.status">
        <dt>{{ textoDoStatus[item.status] }}</dt>
        <dd>
          <!-- O número sozinho não diz aonde o link leva a quem usa leitor de tela. -->
          <RouterLink
            :to="{ path: '/tickets', query: { status: item.status } }"
            :aria-label="`Ver chamados com status ${textoDoStatus[item.status]}: ${item.quantidade}`"
            >{{ item.quantidade }}</RouterLink
          >
        </dd>
      </div>
      <div class="atrasados">
        <dt>Atrasados</dt>
        <dd>
          <RouterLink
            :to="{ path: '/tickets', query: { somenteAtrasados: 'true' } }"
            :aria-label="`Ver chamados atrasados: ${painel.atrasados}`"
            >{{ painel.atrasados }}</RouterLink
          >
        </dd>
      </div>
    </dl>
  </main>
</template>

<style scoped>
/* Cada linha recebe quantos blocos couberem: cinco na tela larga e dois em 375 px. */
dl {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(9rem, 1fr));
  gap: var(--espaco-medio);
  margin: 0;
}

/* O space-between deixa os números de uma linha na mesma altura, mesmo quando só um dos nomes ocupa duas linhas. */
dl > div {
  position: relative;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  padding: var(--espaco-medio);
  border: 1px solid var(--cor-borda);
  border-radius: var(--raio);
  background: var(--cor-superficie);
}

dl > div:hover {
  background: var(--cor-sob-o-mouse);
}

/* Numa linha só dele, porque não é um sexto status: o chamado atrasado já está contado em um dos cinco. */
.atrasados {
  grid-column: 1 / -1;
}

dt {
  color: var(--cor-texto-secundario);
  font-size: var(--texto-pequeno);
  font-weight: 600;
}

dd {
  margin: 0;
  font-size: 1.75rem;
  line-height: 1.2;
}

/* Estende o clique ao bloco inteiro: um número de um algarismo é mais estreito que os 24 px do alvo mínimo (RNF-26). */
dd a::after {
  position: absolute;
  inset: 0;
  content: '';
}
</style>
