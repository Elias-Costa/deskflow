import { ref, watch } from 'vue'

import { ehNaoEncontrado, lerErroDeFormulario } from '@/api/erros'
import { detalharTicket } from '@/api/tickets'
import type { ComentarioResponse, TicketResponse } from '@/types/api'

export function useDetalheDoTicket(id: () => number) {
  const ticket = ref<TicketResponse | null>(null)
  const carregando = ref(true)
  const mensagem = ref('')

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

  return { ticket, carregando, mensagem, adicionarComentario }
}
