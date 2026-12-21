export type Perfil = 'Cliente' | 'Agente' | 'Admin'

export interface AcessoResponse {
  token: string
  nome: string
  perfil: Perfil
}
