import { http } from '@/api/http'
import type { FiltrosDeTickets, ListaDeTicketsResponse, TicketResponse } from '@/types/api'

export async function listarTickets(pagina: number, filtros: FiltrosDeTickets): Promise<ListaDeTicketsResponse> {
  // O Axios deixa fora da URL o filtro que está undefined.
  const resposta = await http.get<ListaDeTicketsResponse>('/api/tickets', { params: { pagina, ...filtros } })

  return resposta.data
}

export async function detalharTicket(id: number): Promise<TicketResponse> {
  const resposta = await http.get<TicketResponse>(`/api/tickets/${id}`)

  return resposta.data
}
