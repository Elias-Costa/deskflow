import { http } from '@/api/http'
import type {
  AbrirTicketRequest,
  AlterarStatusRequest,
  ComentarioResponse,
  ComentarRequest,
  FiltrosDeTickets,
  ListaDeTicketsResponse,
  TicketResponse,
} from '@/types/api'

export async function listarTickets(pagina: number, filtros: FiltrosDeTickets): Promise<ListaDeTicketsResponse> {
  // O Axios deixa fora da URL o filtro que está undefined.
  const resposta = await http.get<ListaDeTicketsResponse>('/api/tickets', { params: { pagina, ...filtros } })

  return resposta.data
}

export async function detalharTicket(id: number): Promise<TicketResponse> {
  const resposta = await http.get<TicketResponse>(`/api/tickets/${id}`)

  return resposta.data
}

export async function abrirTicket(pedido: AbrirTicketRequest): Promise<TicketResponse> {
  const resposta = await http.post<TicketResponse>('/api/tickets', pedido)

  return resposta.data
}

export async function assumirTicket(id: number): Promise<void> {
  await http.post(`/api/tickets/${id}/assumir`)
}

export async function alterarStatusDoTicket(id: number, pedido: AlterarStatusRequest): Promise<void> {
  await http.patch(`/api/tickets/${id}/status`, pedido)
}

export async function comentarTicket(id: number, pedido: ComentarRequest): Promise<ComentarioResponse> {
  const resposta = await http.post<ComentarioResponse>(`/api/tickets/${id}/comentarios`, pedido)

  return resposta.data
}
