import { http } from '@/api/http'
import type { AlterarPerfilRequest, UsuarioResponse } from '@/types/api'

export async function listarUsuarios(): Promise<UsuarioResponse[]> {
  const resposta = await http.get<UsuarioResponse[]>('/api/usuarios')

  return resposta.data
}

export async function alterarPerfilDoUsuario(id: string, pedido: AlterarPerfilRequest): Promise<void> {
  await http.patch(`/api/usuarios/${id}/perfil`, pedido)
}
