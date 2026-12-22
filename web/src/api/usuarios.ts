import { http } from '@/api/http'
import type { UsuarioResponse } from '@/types/api'

export async function listarUsuarios(): Promise<UsuarioResponse[]> {
  const resposta = await http.get<UsuarioResponse[]>('/api/usuarios')

  return resposta.data
}
