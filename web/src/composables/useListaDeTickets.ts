import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import type { LocationQueryValue } from 'vue-router'

import { lerErroDeFormulario } from '@/api/erros'
import { listarTickets } from '@/api/tickets'
import { useSessaoStore } from '@/stores/sessao'
import type { ListaDeTicketsResponse, TicketResumoResponse } from '@/types/api'

// O maior int do .NET. Acima dele, a API responde 400 em vez de dizer qual é a última página.
const MAIOR_PAGINA = 2_147_483_647

// Vem da URL, que qualquer pessoa pode editar: é texto, lista quando o parâmetro se repete, ou nulo quando vem sem valor.
function lerPagina(valor: LocationQueryValue | LocationQueryValue[] | undefined): number {
  if (typeof valor !== 'string' || !/^[1-9][0-9]*$/.test(valor)) {
    return 1
  }

  return Math.min(Number(valor), MAIOR_PAGINA)
}

export function useListaDeTickets() {
  const rota = useRoute()
  const router = useRouter()
  const sessao = useSessaoStore()

  const tickets = ref<TicketResumoResponse[]>([])
  const totalPaginas = ref(0)
  // Começa verdadeiro para que a tela não diga que não há chamados antes de a API responder.
  const carregando = ref(true)
  const mensagem = ref('')

  const pagina = computed(() => lerPagina(rota.query.pagina))
  const idDaPessoa = computed(() => sessao.acesso?.id)

  // Mudar só a query não monta a tela de novo, e por isso a carga acompanha a página. O immediate faz a primeira, que o watch
  // sozinho não faria.
  watch(
    [pagina, idDaPessoa],
    async ([paginaPedida, idAtual], [, idAnterior], aoSerSubstituida) => {
      // Quem saiu não é outra pessoa: a tela já está a caminho do login, e a chamada iria sem token.
      if (!sessao.estaAutenticado) {
        return
      }

      // A resposta de um pedido antigo pode chegar depois da do novo e pôr na tela os chamados de outra página ou de outra pessoa.
      let substituida = false
      aoSerSubstituida(() => {
        substituida = true
      })

      carregando.value = true
      mensagem.value = ''
      if (idAtual !== idAnterior) {
        totalPaginas.value = 0
      }

      let lista: ListaDeTicketsResponse
      try {
        lista = await listarTickets(paginaPedida)
      } catch (erro) {
        if (!substituida) {
          mensagem.value = lerErroDeFormulario(erro).mensagem
          carregando.value = false
        }
        return
      }

      if (substituida) {
        return
      }

      if (lista.totalPaginas > 0 && paginaPedida > lista.totalPaginas) {
        // Com o push, o Voltar do navegador cairia de novo na página que não existe. A troca da URL já faz a nova carga.
        await router.replace({ query: { pagina: lista.totalPaginas } })
        return
      }

      tickets.value = lista.itens
      totalPaginas.value = lista.totalPaginas
      carregando.value = false
    },
    { immediate: true },
  )

  async function irPara(novaPagina: number) {
    await router.push({ query: { pagina: novaPagina } })
  }

  return { tickets, pagina, totalPaginas, carregando, mensagem, irPara }
}
