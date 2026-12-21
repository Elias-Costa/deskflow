import { http } from '@/api/http'
import type { ListaDeTicketsResponse } from '@/types/api'

export async function listarTickets(pagina: number): Promise<ListaDeTicketsResponse> {
  const resposta = await http.get<ListaDeTicketsResponse>('/api/tickets', { params: { pagina } })

  return resposta.data
}
