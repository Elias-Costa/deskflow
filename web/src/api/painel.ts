import { http } from '@/api/http'
import type { PainelResponse } from '@/types/api'

export async function consultarPainel(): Promise<PainelResponse> {
  const resposta = await http.get<PainelResponse>('/api/painel')

  return resposta.data
}
