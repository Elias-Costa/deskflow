import { http } from '@/api/http'
import type { ListaDeTicketsResponse } from '@/types/api'

export async function listarTickets(): Promise<ListaDeTicketsResponse> {
  const resposta = await http.get<ListaDeTicketsResponse>('/api/tickets')

  return resposta.data
}
