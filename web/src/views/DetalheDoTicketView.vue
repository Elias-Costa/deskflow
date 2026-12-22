<script setup lang="ts">
import { ref, useTemplateRef, watch } from 'vue'
import { RouterLink, useRouter } from 'vue-router'

import AcoesDoTicket from '@/components/AcoesDoTicket.vue'
import FormularioDeComentario from '@/components/FormularioDeComentario.vue'
import SeloDeStatus from '@/components/SeloDeStatus.vue'
import { useDetalheDoTicket } from '@/composables/useDetalheDoTicket'
import { textoDaPrioridade, textoDoModulo } from '@/textos/chamado'
import { formatarData } from '@/textos/data'

const props = defineProps<{
  id: number
}>()

const {
  ticket,
  carregando,
  mensagem,
  executandoAcao,
  mensagemDaAcao,
  enviandoComentario,
  adicionarComentario,
  assumir,
  mudarStatus,
} = useDetalheDoTicket(() => props.id)

const router = useRouter()
const enderecoDaLista = ref('/tickets')

// O Vue Router guarda no histórico o endereço de onde a pessoa veio. O da lista traz os filtros e a página, e qualquer outro não
// serve para voltar a ela. A leitura se repete a cada chamado, porque ir de um a outro não monta a tela de novo.
watch(
  () => props.id,
  () => {
    const anterior = router.options.history.state.back
    const veioDaLista = typeof anterior === 'string' && router.resolve(anterior).path === '/tickets'
    enderecoDaLista.value = veioDaLista ? anterior : '/tickets'
  },
  { immediate: true },
)

const tela = useTemplateRef('tela')
const titulo = useTemplateRef('titulo')
const statusAtual = useTemplateRef('statusAtual')

// Ao chegar aqui, o foco espera no main, porque o título só aparece com o chamado. Se a pessoa já foi para outro lugar, como o
// menu, o foco não é tirado de lá.
watch(titulo, (tituloNaTela) => {
  if (tituloNaTela !== null && document.activeElement === tela.value) {
    tituloNaTela.focus()
  }
})

// O botão da ação fica desabilitado e depois some, e quem usa o teclado perderia o lugar na tela. No status, o leitor de tela também
// lê o resultado. Se a pessoa já está em outro campo, como o do comentário, o foco não é tirado de lá. O flush espera a tela mudar.
watch(
  executandoAcao,
  (executando) => {
    if (!executando && document.activeElement === document.body) {
      statusAtual.value?.focus()
    }
  },
  { flush: 'post' },
)
</script>

<template>
  <main ref="tela" tabindex="-1">
    <!-- Fica fora das condições para que o chamado não encontrado também tenha saída. -->
    <RouterLink :to="enderecoDaLista" class="voltar">Voltar aos chamados</RouterLink>

    <p v-if="carregando">Carregando chamado...</p>
    <p v-else-if="mensagem" role="alert">{{ mensagem }}</p>

    <template v-else-if="ticket">
      <h1 ref="titulo" tabindex="-1">{{ ticket.titulo }}</h1>

      <!-- A ordem aqui é a da tela estreita, que o teclado e o leitor de tela também seguem: o status e as ações vêm antes da
           conversa, que pode ser longa. Na tela larga, só o CSS muda o lugar de cada parte. -->
      <div class="colunas">
        <div class="situacao bloco">
          <!-- O nome do grupo é o próprio status, para que o leitor de tela o leia ao receber o foco. -->
          <div
            ref="statusAtual"
            class="status-atual"
            role="group"
            aria-labelledby="rotulo-do-status valor-do-status"
            tabindex="-1"
          >
            <dl>
              <div>
                <dt id="rotulo-do-status">Status</dt>
                <dd id="valor-do-status"><SeloDeStatus :status="ticket.status" :atrasado="ticket.atrasado" /></dd>
              </div>
            </dl>
          </div>

          <!-- Fica fora das ações porque o chamado que outra pessoa fechou não tem nenhuma, e a recusa ainda precisa aparecer. -->
          <p v-if="mensagemDaAcao" role="alert">{{ mensagemDaAcao }}</p>
          <AcoesDoTicket
            :status="ticket.status"
            :responsavel="ticket.responsavel"
            :executando="executandoAcao || enviandoComentario"
            @assumir="assumir"
            @mudar-status="mudarStatus"
          />

          <dl>
            <div>
              <dt>Número</dt>
              <dd>{{ ticket.id }}</dd>
            </div>
            <div>
              <dt>Prioridade</dt>
              <dd>{{ textoDaPrioridade[ticket.prioridade] }}</dd>
            </div>
            <div>
              <dt>Módulo</dt>
              <dd>{{ textoDoModulo[ticket.modulo] }}</dd>
            </div>
            <div>
              <dt>Solicitante</dt>
              <dd>{{ ticket.solicitante.nome }}</dd>
            </div>
            <div>
              <dt>Responsável</dt>
              <dd>{{ ticket.responsavel?.nome ?? 'Sem responsável' }}</dd>
            </div>
            <div>
              <dt>Aberto em</dt>
              <dd>{{ formatarData(ticket.abertoEm) }}</dd>
            </div>
            <div>
              <dt>Prazo</dt>
              <dd>{{ formatarData(ticket.prazo) }}</dd>
            </div>
            <div v-if="ticket.resolvidoEm !== null">
              <dt>Resolvido em</dt>
              <dd>{{ formatarData(ticket.resolvidoEm) }}</dd>
            </div>
          </dl>
        </div>

        <div class="conversa">
          <h2>Descrição</h2>
          <p class="descricao bloco">{{ ticket.descricao }}</p>

          <h2>Comentários</h2>
          <p v-if="ticket.comentarios.length === 0" class="sem-comentarios">Nenhum comentário ainda.</p>
          <ol v-else class="bloco">
            <!-- O comentário não tem Id na resposta. A posição serve de chave porque nenhum é editado, apagado nem muda de lugar
                 (RN-06). -->
            <li v-for="(comentario, posicao) in ticket.comentarios" :key="posicao">
              <p class="autoria">
                <span class="autor">{{ comentario.autor.nome }}</span>
                <span class="data">{{ formatarData(comentario.comentadoEm) }}</span>
              </p>
              <p class="texto">{{ comentario.texto }}</p>
            </li>
          </ol>

          <!-- Chamado fechado não recebe comentários (RN-06). -->
          <FormularioDeComentario
            v-if="ticket.status !== 'Fechado'"
            v-model:enviando="enviandoComentario"
            :ticket-id="ticket.id"
            :acao-em-andamento="executandoAcao"
            @comentado="adicionarComentario"
          />
        </div>
      </div>
    </template>
  </main>
</template>

<style scoped>
/* O título, os nomes, a descrição e os comentários são digitados por alguém e podem vir sem nenhum espaço. Sem a quebra, eles
   alargariam a tela. */
main {
  overflow-wrap: anywhere;
}

/* Como bloco, o link tem a altura da linha, e não só a das letras. */
.voltar {
  display: inline-block;
  margin-bottom: 0.75rem;
  padding: var(--espaco-minimo) 0;
  color: var(--cor-texto-secundario);
  font-size: var(--texto-pequeno);
  font-weight: 600;
  text-decoration: none;
}

.voltar:hover {
  color: var(--cor-principal);
}

/* O texto vazio depois da barra esconde a seta do leitor de tela. */
.voltar::before {
  margin-right: 0.375rem;
  content: '←' / '';
}

/* O minmax com 0 impede que o conteúdo alargue a coluna. */
.colunas {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--espaco-grande);
}

@media (min-width: 56rem) {
  .colunas {
    grid-template-columns: minmax(0, 1fr) 21rem;
    align-items: start;
  }

  .situacao {
    grid-column: 2;
  }

  /* Sem a linha, a conversa iria para baixo da situação, que vem antes no HTML. */
  .conversa {
    grid-column: 1;
    grid-row: 1;
  }
}

/* O gap separa as partes sem depender de quais aparecem: o erro e as ações nem sempre estão na tela. */
.situacao {
  display: grid;
  gap: 1.25rem;
}

.situacao [role='alert'] {
  margin: 0;
}

.situacao > dl {
  padding-top: var(--espaco-medio);
  border-top: 1px solid var(--cor-borda);
}

h2 {
  margin: var(--espaco-grande) 0 0.75rem;
  font-size: var(--texto-secao);
  line-height: 1.25;
}

/* A distância até o que vem antes já é a das colunas. */
h2:first-child {
  margin-top: 0;
}

dl {
  margin: 0;
  font-size: var(--texto-pequeno);
}

dl > div {
  display: grid;
  grid-template-columns: 6.5rem 1fr;
  gap: var(--espaco-pequeno);
  padding: 0.3125rem 0;
}

dt {
  color: var(--cor-texto-secundario);
}

/* O nome fica em cima para que o status e o atraso caibam na mesma linha. */
.status-atual dl > div {
  grid-template-columns: 1fr;
  gap: var(--espaco-minimo);
  padding: 0;
}

dd {
  margin: 0;
}

/* O HTML junta as linhas de um texto numa só. Aqui, elas ficam como a pessoa digitou. */
.descricao,
.texto {
  white-space: pre-wrap;
}

.descricao,
.texto,
.sem-comentarios {
  margin: 0;
}

.sem-comentarios {
  color: var(--cor-texto-secundario);
}

/* O respiro de cima e de baixo é o de cada comentário, para que a linha entre dois fique no meio deles. */
ol {
  margin: 0;
  padding-block: 0;
  list-style: none;
}

li {
  padding: 1.25rem 0;
}

li + li {
  border-top: 1px solid var(--cor-borda);
}

.autoria {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  column-gap: var(--espaco-pequeno);
  margin: 0 0 var(--espaco-minimo);
}

.autor {
  font-weight: 600;
}

.data {
  color: var(--cor-texto-secundario);
  font-size: var(--texto-pequeno);
}
</style>
