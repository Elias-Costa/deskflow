import { onMounted, ref } from 'vue'

import { lerErroDeFormulario } from '@/api/erros'
import { listarTickets } from '@/api/tickets'
import type { TicketResumoResponse } from '@/types/api'

export function useListaDeTickets() {
  const tickets = ref<TicketResumoResponse[]>([])
  // Começa verdadeiro para que a tela não diga que não há chamados antes de a API responder.
  const carregando = ref(true)
  const mensagem = ref('')

  async function carregar() {
    try {
      const lista = await listarTickets()
      tickets.value = lista.itens
    } catch (erro) {
      mensagem.value = lerErroDeFormulario(erro).mensagem
    } finally {
      carregando.value = false
    }
  }

  onMounted(carregar)

  return { tickets, carregando, mensagem }
}
