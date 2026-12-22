<script setup lang="ts">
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
        <dd>{{ item.quantidade }}</dd>
      </div>
      <div class="atrasados">
        <dt>Atrasados</dt>
        <dd>{{ painel.atrasados }}</dd>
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
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  padding: var(--espaco-medio);
  border: 1px solid var(--cor-borda);
  border-radius: var(--raio);
  background: var(--cor-superficie);
}

/* Numa linha só dele, porque não é um sexto status: o chamado atrasado já está contado em um dos cinco. */
.atrasados {
  grid-column: 1 / -1;
}

dt {
  font-weight: 600;
}

dd {
  margin: 0;
  font-size: 1.75rem;
  line-height: 1.2;
}
</style>
