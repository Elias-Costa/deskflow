<script setup lang="ts">
import { RouterLink } from 'vue-router'

import SeloDeStatus from '@/components/SeloDeStatus.vue'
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
        <dt><SeloDeStatus :status="item.status" :atrasado="false" /></dt>
        <dd>
          <!-- O número sozinho não diz aonde o link leva a quem usa leitor de tela. -->
          <RouterLink
            :to="{ path: '/tickets', query: { status: item.status } }"
            :aria-label="`Ver chamados com status ${textoDoStatus[item.status]}: ${item.quantidade}`"
            >{{ item.quantidade }}</RouterLink
          >
        </dd>
      </div>
      <div class="atrasados" :class="{ 'com-atraso': painel.atrasados > 0 }">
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
/* Cada linha recebe quantos blocos couberem, e em 375 px são dois. */
dl {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(9.5rem, 1fr));
  gap: var(--espaco-medio);
  margin: 0;
}

/* Os cinco status ficam numa linha só. Pela regra de cima, haveria lugar para um sexto bloco, que ficaria vazio. */
@media (min-width: 56rem) {
  dl {
    grid-template-columns: repeat(5, 1fr);
  }
}

/* O space-between deixa os números de uma linha na mesma altura, mesmo quando só um dos nomes ocupa duas linhas. */
dl > div {
  position: relative;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: var(--espaco-medio);
  padding: 1.25rem;
  border: 1px solid var(--cor-borda);
  border-radius: var(--raio-do-bloco);
  background: var(--cor-superficie);
  transition: border-color 120ms;
}

dl > div:hover {
  border-color: var(--cor-principal);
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

/* Na lista, o nome do status não quebra. Aqui, o bloco de 375 px é mais estreito que o nome mais comprido. */
dt :deep(.status) {
  align-items: baseline;
  white-space: normal;
}

dd {
  margin: 0;
  font-size: 2.25rem;
  font-weight: 650;
  letter-spacing: -0.02em;
  line-height: 1;
}

dd a {
  color: var(--cor-texto);
  text-decoration: none;
}

.com-atraso dt,
.com-atraso dd a {
  color: var(--cor-atraso);
}

/* Estende o clique ao bloco inteiro: um número de um algarismo é mais estreito que os 24 px do alvo mínimo (RNF-26). A seta mostra
   que o bloco leva a outra tela, e o texto vazio depois da barra a esconde do leitor de tela, que já lê o nome do link. */
dd a::after {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: flex-end;
  justify-content: flex-end;
  padding: 1.25rem;
  border-radius: var(--raio-do-bloco);
  color: var(--cor-texto-secundario);
  content: '→' / '';
  font-size: var(--texto-normal);
  font-weight: 400;
}

dl > div:hover a::after {
  color: var(--cor-principal);
}

/* O contorno fica no bloco, que é a área que o clique alcança, e não só em volta do número. */
dd a:focus-visible {
  outline: none;
}

dd a:focus-visible::after {
  outline: 2px solid var(--cor-principal);
  outline-offset: 2px;
}
</style>
