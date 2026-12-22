<script setup lang="ts">
import { RouterLink } from 'vue-router'

import BuscaDaLista from '@/components/BuscaDaLista.vue'
import FiltrosDaLista from '@/components/FiltrosDaLista.vue'
import PaginacaoDaLista from '@/components/PaginacaoDaLista.vue'
import SeloDeStatus from '@/components/SeloDeStatus.vue'
import { useListaDeTickets } from '@/composables/useListaDeTickets'
import { useSessaoStore } from '@/stores/sessao'
import { textoDaPrioridade } from '@/textos/chamado'
import { formatarData } from '@/textos/data'

const sessao = useSessaoStore()
const { tickets, pagina, filtros, totalPaginas, carregando, mensagem, errosPorCampo, irPara, filtrar } =
  useListaDeTickets()
</script>

<template>
  <main>
    <h1 tabindex="-1">Chamados</h1>

    <p><RouterLink to="/tickets/novo">Abrir chamado</RouterLink></p>

    <BuscaDaLista :filtros="filtros" :erros="errosPorCampo.busca" @mudar="filtrar" />
    <FiltrosDaLista :filtros="filtros" @mudar="filtrar" />

    <p v-if="carregando">Carregando chamados...</p>
    <p v-else-if="mensagem" role="alert">{{ mensagem }}</p>
    <template v-else-if="errosPorCampo.busca">
      <!-- Vazio de propósito: a busca foi recusada, e o motivo está ao lado do campo. A lista de antes não responde a ela, e dizer
           que nenhum chamado foi encontrado seria mentira. -->
    </template>
    <p v-else-if="tickets.length === 0">Nenhum chamado encontrado.</p>

    <table v-else>
      <thead>
        <tr>
          <th scope="col">Número</th>
          <th scope="col">Título</th>
          <th scope="col">Status</th>
          <th scope="col">Prioridade</th>
          <th v-if="sessao.ehAtendente" scope="col">Solicitante</th>
          <th scope="col">Responsável</th>
          <th scope="col">Prazo</th>
        </tr>
      </thead>
      <tbody>
        <!-- O data-nome repete o nome da coluna porque, em tela estreita, o cabeçalho some e o CSS mostra o nome em cada dado. -->
        <tr v-for="ticket in tickets" :key="ticket.id">
          <td data-nome="Número">{{ ticket.id }}</td>
          <td data-nome="Título" class="texto-livre">
            <RouterLink :to="`/tickets/${ticket.id}`">{{ ticket.titulo }}</RouterLink>
          </td>
          <td data-nome="Status"><SeloDeStatus :status="ticket.status" :atrasado="ticket.atrasado" /></td>
          <td data-nome="Prioridade">{{ textoDaPrioridade[ticket.prioridade] }}</td>
          <td v-if="sessao.ehAtendente" data-nome="Solicitante" class="texto-livre">{{ ticket.solicitante.nome }}</td>
          <td data-nome="Responsável" class="texto-livre">{{ ticket.responsavel?.nome ?? 'Sem responsável' }}</td>
          <td data-nome="Prazo">{{ formatarData(ticket.prazo) }}</td>
        </tr>
      </tbody>
    </table>

    <!-- Continua na tela durante a carga: se saísse, quem usa o teclado perderia o foco do botão a cada página. -->
    <PaginacaoDaLista
      v-if="totalPaginas > 0 && !errosPorCampo.busca"
      :pagina="pagina"
      :total-paginas="totalPaginas"
      @mudar="irPara"
    />
  </main>
</template>

<style scoped>
table {
  width: 100%;
  border-collapse: collapse;
  background: var(--cor-superficie);
}

th,
td {
  padding: var(--espaco-pequeno);
  border-bottom: 1px solid var(--cor-borda);
  text-align: left;
  vertical-align: top;
}

/* O título e os nomes são digitados por alguém e podem vir sem nenhum espaço. Sem a quebra, eles alargariam a tela. O mínimo
   impede que a coluna encolha até partir um nome comum no meio. */
.texto-livre {
  min-width: 7rem;
  overflow-wrap: anywhere;
}

/* Abaixo desta largura, as sete colunas não cabem lado a lado, e cada chamado vira um bloco. */
@media (max-width: 56rem) {
  thead {
    display: none;
  }

  table,
  tbody,
  tr {
    display: block;
  }

  table {
    background: none;
  }

  tr {
    margin-bottom: var(--espaco-medio);
    padding: var(--espaco-pequeno);
    border: 1px solid var(--cor-borda);
    border-radius: var(--raio);
    background: var(--cor-superficie);
  }

  td {
    display: grid;
    grid-template-columns: 7rem 1fr;
    gap: var(--espaco-pequeno);
    padding: calc(var(--espaco-pequeno) / 2) 0;
    border-bottom: none;
  }

  td::before {
    content: attr(data-nome);
    font-weight: 600;
  }
}
</style>
