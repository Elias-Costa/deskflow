import { http } from '@/api/http'
import type { FiltrosDeTickets, ListaDeTicketsResponse } from '@/types/api'

export async function listarTickets(pagina: number, filtros: FiltrosDeTickets): Promise<ListaDeTicketsResponse> {
  // O Axios deixa fora da URL o filtro que está undefined.
  const resposta = await http.get<ListaDeTicketsResponse>('/api/tickets', { params: { pagina, ...filtros } })

  return resposta.data
}
