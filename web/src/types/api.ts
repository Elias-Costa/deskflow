export type Perfil = 'Cliente' | 'Agente' | 'Admin'

export type StatusTicket = 'Aberto' | 'EmAtendimento' | 'AguardandoCliente' | 'Resolvido' | 'Fechado'

export type Prioridade = 'Baixa' | 'Media' | 'Alta' | 'Critica'

export type Modulo = 'Vendas' | 'Estoque' | 'Fiscal' | 'Financeiro' | 'ReceituarioAgronomico' | 'Outro'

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

export interface PessoaResponse {
  id: string
  nome: string
}

export interface TicketResumoResponse {
  id: number
  titulo: string
  status: StatusTicket
  prioridade: Prioridade
  solicitante: PessoaResponse
  // Nulo enquanto ninguém assumiu o chamado.
  responsavel: PessoaResponse | null
  prazo: string
  atrasado: boolean
}

export interface ComentarioResponse {
  autor: PessoaResponse
  texto: string
  comentadoEm: string
}

export interface TicketResponse {
  id: number
  titulo: string
  descricao: string
  prioridade: Prioridade
  modulo: Modulo
  status: StatusTicket
  solicitante: PessoaResponse
  // Nulo enquanto ninguém assumiu o chamado.
  responsavel: PessoaResponse | null
  abertoEm: string
  prazo: string
  // Nulo enquanto o chamado não foi resolvido, e de novo quando ele é reaberto (RN-05).
  resolvidoEm: string | null
  atrasado: boolean
  comentarios: ComentarioResponse[]
}

export interface AbrirTicketRequest {
  titulo: string
  descricao: string
  // Nulos enquanto a pessoa não escolhe. Quem recusa a falta é a API.
  modulo: Modulo | null
  prioridade: Prioridade | null
}

export interface AlterarStatusRequest {
  status: StatusTicket
}

export interface ComentarRequest {
  texto: string
}

export interface ListaDeTicketsResponse {
  itens: TicketResumoResponse[]
  total: number
  pagina: number
  tamanhoPagina: number
  totalPaginas: number
}

export interface FiltrosDeTickets {
  // Sem valor, a lista não é filtrada por ele.
  status?: StatusTicket
  prioridade?: Prioridade
  modulo?: Modulo
  busca?: string
  somenteAtrasados: boolean
}

export interface QuantidadePorStatusResponse {
  status: StatusTicket
  quantidade: number
}

export interface PainelResponse {
  // Sempre os cinco status, com zero em quem não tem chamado (RF-09).
  porStatus: QuantidadePorStatusResponse[]
  atrasados: number
}

export interface UsuarioResponse {
  id: string
  nome: string
  email: string
  perfil: Perfil
}

export interface AlterarPerfilRequest {
  perfil: Perfil
}

export interface ProblemDetails {
  // Falta no 400 de validação, que explica o erro campo a campo em errors.
  detail?: string
  // Só vem no 400 de validação. A chave é o nome do campo no JSON, como "email".
  errors?: Record<string, string[]>
}
