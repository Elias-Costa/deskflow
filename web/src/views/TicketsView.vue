<script setup lang="ts">
import { computed, useTemplateRef } from 'vue'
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
const {
  tickets,
  pagina,
  filtros,
  temFiltroAtivo,
  totalPaginas,
  carregando,
  mensagem,
  errosPorCampo,
  irPara,
  filtrar,
  limparFiltros,
} = useListaDeTickets()

const titulo = useTemplateRef('titulo')
const busca = useTemplateRef('busca')

// A busca recusada fica de fora: o motivo está ao lado do campo. A lista de antes não responde a ela, e dizer que nenhum chamado
// foi encontrado seria mentira.
const temResposta = computed(() => !carregando.value && mensagem.value === '' && !errosPorCampo.value.busca)
const listaVazia = computed(() => temResposta.value && tickets.value.length === 0)

const aviso = computed(() => {
  if (carregando.value) {
    return 'Carregando chamados...'
  }

  return listaVazia.value ? 'Nenhum chamado encontrado.' : ''
})

async function limpar() {
  busca.value?.esvaziar()
  // O botão some ao limpar, e quem usa o teclado perderia o lugar na tela.
  titulo.value?.focus()
  await limparFiltros()
}
</script>

<template>
  <main>
    <div class="topo">
      <h1 ref="titulo" tabindex="-1">Chamados</h1>
      <RouterLink to="/tickets/novo" class="botao principal">Abrir chamado</RouterLink>
    </div>

    <div class="consulta">
      <BuscaDaLista ref="busca" :filtros="filtros" :erros="errosPorCampo.busca" @mudar="filtrar" />
      <FiltrosDaLista :filtros="filtros" :tem-filtro-ativo="temFiltroAtivo" @mudar="filtrar" @limpar="limpar" />
    </div>

    <div class="aviso">
      <!-- Fica na tela mesmo sem texto: o leitor de tela só avisa a mudança num elemento que já estava lá. -->
      <p role="status">{{ aviso }}</p>
      <button v-if="listaVazia && temFiltroAtivo" type="button" @click="limpar">Limpar filtros</button>
    </div>
    <p v-if="mensagem" role="alert">{{ mensagem }}</p>

    <table v-if="temResposta && !listaVazia">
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
          <td data-nome="Número" class="numero secundario">{{ ticket.id }}</td>
          <td data-nome="Título" class="titulo texto-livre">
            <RouterLink :to="`/tickets/${ticket.id}`">{{ ticket.titulo }}</RouterLink>
          </td>
          <td data-nome="Status"><SeloDeStatus :status="ticket.status" :atrasado="ticket.atrasado" /></td>
          <td data-nome="Prioridade">{{ textoDaPrioridade[ticket.prioridade] }}</td>
          <td v-if="sessao.ehAtendente" data-nome="Solicitante" class="texto-livre secundario">{{ ticket.solicitante.nome }}</td>
          <td data-nome="Responsável" class="texto-livre secundario">{{ ticket.responsavel?.nome ?? 'Sem responsável' }}</td>
          <td data-nome="Prazo" class="prazo">{{ formatarData(ticket.prazo) }}</td>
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
/* Com o texto ampliado, o link passa para a linha de baixo em vez de sair da tela. */
.topo {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  align-items: center;
  gap: var(--espaco-pequeno) var(--espaco-medio);
  margin-bottom: var(--espaco-largo);
}

.topo h1 {
  margin: 0;
}

.consulta {
  display: grid;
  gap: 0.75rem;
  margin-bottom: var(--espaco-largo);
}

.aviso {
  color: var(--cor-texto-secundario);
  text-align: center;
}

.aviso p {
  margin: var(--espaco-grande) 0 var(--espaco-medio);
}

/* Sem texto, a margem abriria um vão entre os filtros e a tabela. */
.aviso p:empty {
  margin: 0;
}

.secundario {
  color: var(--cor-texto-secundario);
}

/* Com todos os algarismos da mesma largura, os números e as datas de cada linha ficam alinhados com os da linha de cima. */
.numero,
.prazo {
  font-variant-numeric: tabular-nums;
}

/* A data e a hora em duas linhas dobrariam a altura de todas as linhas da tabela. */
.prazo {
  white-space: nowrap;
}

/* O link ocupa a célula inteira, para que o clique não precise acertar as letras. */
.titulo a {
  display: block;
  margin: -0.625rem -0.75rem;
  padding: 0.625rem 0.75rem;
  color: var(--cor-texto);
  font-weight: 600;
  text-decoration: none;
}

/* Para dentro, porque o contorno cairia sobre as linhas da tabela. */
.titulo a:focus-visible {
  outline-offset: -2px;
}

tr:hover .titulo a {
  color: var(--cor-principal);
}

.titulo a:hover {
  text-decoration: underline;
}

@media (max-width: 60rem) {
  .titulo a {
    margin: 0;
    padding: 0;
  }
}
</style>
