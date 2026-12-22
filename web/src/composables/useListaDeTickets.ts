import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import type { LocationQueryValue } from 'vue-router'

import { lerErroDeFormulario } from '@/api/erros'
import { listarTickets } from '@/api/tickets'
import { useSessaoStore } from '@/stores/sessao'
import { textoDaPrioridade, textoDoModulo, textoDoStatus } from '@/textos/chamado'
import type { FiltrosDeTickets, ListaDeTicketsResponse, TicketResumoResponse } from '@/types/api'

// O maior int do .NET. Acima dele, a API responde 400 em vez de dizer qual é a última página.
const MAIOR_PAGINA = 2_147_483_647

// Vem da URL, que qualquer pessoa pode editar: é texto, lista quando o parâmetro se repete, ou nulo quando vem sem valor.
type ValorDaUrl = LocationQueryValue | LocationQueryValue[] | undefined

function lerPagina(valor: ValorDaUrl): number {
  if (typeof valor !== 'string' || !/^[1-9][0-9]*$/.test(valor)) {
    return 1
  }

  return Math.min(Number(valor), MAIOR_PAGINA)
}

// As chaves dos textos são todos os valores que existem. O que não está nelas a API recusaria com 400, e conta como sem filtro.
function lerOpcao<Opcao extends string>(valor: ValorDaUrl, textos: Record<Opcao, string>): Opcao | undefined {
  // O operador in aceitaria também os nomes que todo objeto do JavaScript tem, como "constructor".
  if (typeof valor !== 'string' || !Object.hasOwn(textos, valor)) {
    return undefined
  }

  return valor as Opcao
}

// O tamanho não é conferido aqui: quem recusa o texto longo demais é a API, com a mensagem que a tela mostra.
function lerBusca(valor: ValorDaUrl): string | undefined {
  if (typeof valor !== 'string' || valor === '') {
    return undefined
  }

  return valor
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
  const errosPorCampo = ref<Record<string, string[]>>({})

  const pagina = computed(() => lerPagina(rota.query.pagina))
  const filtros = computed<FiltrosDeTickets>(() => ({
    status: lerOpcao(rota.query.status, textoDoStatus),
    prioridade: lerOpcao(rota.query.prioridade, textoDaPrioridade),
    modulo: lerOpcao(rota.query.modulo, textoDoModulo),
    busca: lerBusca(rota.query.busca),
    somenteAtrasados: rota.query.somenteAtrasados === 'true',
  }))
  const temFiltroAtivo = computed(
    () =>
      filtros.value.status !== undefined ||
      filtros.value.prioridade !== undefined ||
      filtros.value.modulo !== undefined ||
      filtros.value.busca !== undefined ||
      filtros.value.somenteAtrasados,
  )
  const idDaPessoa = computed(() => sessao.acesso?.id)
  const perfil = computed(() => sessao.acesso?.perfil)

  // Mudar só a query não monta a tela de novo, e por isso a carga acompanha a página e os filtros. O perfil entra na conta
  // porque a mesma pessoa pode voltar sem ser mais atendente, e não pode continuar vendo os chamados dos outros (RN-07). O immediate
  // faz a primeira, que o watch sozinho não faria.
  watch(
    [pagina, filtros, idDaPessoa, perfil],
    async (
      [paginaPedida, filtrosPedidos, idAtual, perfilAtual],
      [, , idAnterior, perfilAnterior],
      aoSerSubstituida,
    ) => {
      // Quem saiu não é outra pessoa: a tela já está a caminho do login, e a chamada iria sem token.
      if (!sessao.estaAutenticado) {
        return
      }

      // A resposta de um pedido antigo pode chegar depois da do novo e pôr na tela os chamados de outra página, de outro filtro ou
      // de outra pessoa.
      let substituida = false
      aoSerSubstituida(() => {
        substituida = true
      })

      carregando.value = true
      mensagem.value = ''
      errosPorCampo.value = {}
      if (idAtual !== idAnterior || perfilAtual !== perfilAnterior) {
        totalPaginas.value = 0
      }

      let lista: ListaDeTicketsResponse
      try {
        lista = await listarTickets(paginaPedida, filtrosPedidos)
      } catch (erro) {
        if (!substituida) {
          const erroLido = lerErroDeFormulario(erro)
          mensagem.value = erroLido.mensagem
          errosPorCampo.value = erroLido.errosPorCampo
          carregando.value = false
        }
        return
      }

      if (substituida) {
        return
      }

      if (lista.totalPaginas > 0 && paginaPedida > lista.totalPaginas) {
        // Com o push, o Voltar do navegador cairia de novo na página que não existe. A troca da URL já faz a nova carga.
        await router.replace({ query: { ...rota.query, pagina: lista.totalPaginas } })
        return
      }

      tickets.value = lista.itens
      totalPaginas.value = lista.totalPaginas
      carregando.value = false
    },
    { immediate: true },
  )

  async function irPara(novaPagina: number) {
    await router.push({ query: { ...rota.query, pagina: novaPagina } })
  }

  // Quem muda o filtro só muda a URL, e a carga vem da mudança dela. O undefined tira o parâmetro da URL, e sem a página a lista
  // volta à primeira.
  async function filtrar(novosFiltros: FiltrosDeTickets) {
    await router.push({
      query: {
        ...rota.query,
        ...novosFiltros,
        somenteAtrasados: novosFiltros.somenteAtrasados ? 'true' : undefined,
        pagina: undefined,
      },
    })
  }

  // Com o push, o Voltar do navegador desfaz a limpeza.
  async function limparFiltros() {
    await router.push({ query: {} })
  }

  return {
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
  }
}
