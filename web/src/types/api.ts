export type Perfil = 'Cliente' | 'Agente' | 'Admin'

export interface AcessoResponse {
  token: string
  id: string
  nome: string
  perfil: Perfil
}

export interface EntrarRequest {
  email: string
  senha: string
}

export interface CadastrarRequest {
  nome: string
  email: string
  senha: string
}

export interface ProblemDetails {
  // Falta no 400 de validação, que explica o erro campo a campo em errors.
  detail?: string
  // Só vem no 400 de validação. A chave é o nome do campo no JSON, como "email".
  errors?: Record<string, string[]>
}
