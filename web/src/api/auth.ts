import { http } from '@/api/http'
import type { AcessoResponse, CadastrarRequest, EntrarRequest } from '@/types/api'

export async function entrar(pedido: EntrarRequest): Promise<AcessoResponse> {
  const resposta = await http.post<AcessoResponse>('/api/auth/login', pedido)

  return resposta.data
}

export async function cadastrar(pedido: CadastrarRequest): Promise<AcessoResponse> {
  const resposta = await http.post<AcessoResponse>('/api/auth/registrar', pedido)

  return resposta.data
}
