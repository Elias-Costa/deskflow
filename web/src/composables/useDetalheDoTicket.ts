import { ref, watch } from 'vue'

import { ehConflito, ehNaoEncontrado, ehRegraViolada, lerErroDeFormulario } from '@/api/erros'
import { alterarStatusDoTicket, assumirTicket, detalharTicket } from '@/api/tickets'
import type { ComentarioResponse, StatusTicket, TicketResponse } from '@/types/api'

export function useDetalheDoTicket(id: () => number) {
  const ticket = ref<TicketResponse | null>(null)
  const carregando = ref(true)
  const mensagem = ref('')
  const executandoAcao = ref(false)
  // Separada da mensagem de cima, que toma o lugar do chamado: a recusa de uma ação aparece junto com ele.
  const mensagemDaAcao = ref('')
  // Quem preenche é o formulário. Uma ação e um comentário não esperam a API ao mesmo tempo: a nova busca da ação troca o chamado
  // inteiro, e o comentário que chegasse no meio dela sumiria da tela ou apareceria duas vezes (RF-08).
  const enviandoComentario = ref(false)

  // De um chamado para outro, só o número do endereço muda, e o Vue Router mantém a mesma tela montada. Por isso a carga
  // acompanha o número. O immediate faz a primeira, que o watch sozinho não faria.
  watch(
    id,
    async (idPedido, _idAnterior, aoSerSubstituida) => {
      // A resposta de um pedido antigo pode chegar depois da do novo e pôr na tela o chamado de outro endereço.
      let substituida = false
      aoSerSubstituida(() => {
        substituida = true
      })

      carregando.value = true
      mensagem.value = ''
      // O que era de uma ação ou de um comentário do chamado anterior não vale para este. O formulário dele sai da tela, e o fim do
      // envio não chegaria aqui.
      executandoAcao.value = false
      mensagemDaAcao.value = ''
      enviandoComentario.value = false

      let detalhe: TicketResponse
      try {
        detalhe = await detalharTicket(idPedido)
      } catch (erro) {
        if (!substituida) {
          // Nem todo 404 traz a explicação da API: a rota dela não aceita um número grande demais, e o erro sai sem detail.
          mensagem.value = ehNaoEncontrado(erro) ? 'Chamado não encontrado.' : lerErroDeFormulario(erro).mensagem
          carregando.value = false
        }
        return
      }

      if (substituida) {
        return
      }

      ticket.value = detalhe
      carregando.value = false
    },
    { immediate: true },
  )

  // O comentário mais novo é sempre o último, como na ordem da API. Por isso não é preciso buscar o chamado de novo.
  function adicionarComentario(comentario: ComentarioResponse) {
    ticket.value?.comentarios.push(comentario)
  }

  async function executarAcao(acao: (idDoTicket: number) => Promise<void>) {
    const idDaAcao = id()
    executandoAcao.value = true
    mensagemDaAcao.value = ''

    let mensagemNova = ''
    let precisaBuscar = true
    try {
      await acao(idDaAcao)
    } catch (erro) {
      mensagemNova = lerErroDeFormulario(erro).mensagem
      // Nos dois casos, outra pessoa mudou o chamado, e a tela ainda oferece as ações do status antigo: no 422, antes do pedido, e
      // no 409, ao mesmo tempo (RNF-10).
      precisaBuscar = ehRegraViolada(erro) || ehConflito(erro)
    }

    // Busca sem passar pelo carregando, que tiraria o chamado da tela e, com ele, um comentário começado.
    let detalhe: TicketResponse | null = null
    if (precisaBuscar) {
      try {
        detalhe = await detalharTicket(idDaAcao)
      } catch {
        // Depois de uma recusa, é ela que a pessoa precisa ler. Depois do sucesso, só dizer que o servidor não respondeu faria
        // parecer que a mudança não foi feita.
        if (mensagemNova === '') {
          mensagemNova = 'A mudança foi feita, mas não foi possível atualizar a tela. Recarregue a página.'
        }
      }
    }

    // A pessoa pode ter ido a outro chamado enquanto a API respondia.
    if (id() !== idDaAcao) {
      return
    }

    if (detalhe !== null) {
      ticket.value = detalhe
    }
    mensagemDaAcao.value = mensagemNova
    // Só agora os botões voltam: antes da nova busca, eles ainda eram os do status antigo.
    executandoAcao.value = false
  }

  async function assumir() {
    await executarAcao(assumirTicket)
  }

  async function mudarStatus(novoStatus: StatusTicket) {
    await executarAcao((idDoTicket) => alterarStatusDoTicket(idDoTicket, { status: novoStatus }))
  }

  return {
    ticket,
    carregando,
    mensagem,
    executandoAcao,
    mensagemDaAcao,
    enviandoComentario,
    adicionarComentario,
    assumir,
    mudarStatus,
  }
}
