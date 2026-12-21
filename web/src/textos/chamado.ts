import type { Modulo, Prioridade, StatusTicket } from '@/types/api'

// O Record exige um texto para cada valor: se um tipo ganhar um valor novo, o type-check acusa aqui o que falta.
export const textoDoStatus: Record<StatusTicket, string> = {
  Aberto: 'Aberto',
  EmAtendimento: 'Em atendimento',
  AguardandoCliente: 'Aguardando cliente',
  Resolvido: 'Resolvido',
  Fechado: 'Fechado',
}

export const textoDaPrioridade: Record<Prioridade, string> = {
  Baixa: 'Baixa',
  Media: 'Média',
  Alta: 'Alta',
  Critica: 'Crítica',
}

export const textoDoModulo: Record<Modulo, string> = {
  Vendas: 'Vendas',
  Estoque: 'Estoque',
  Fiscal: 'Fiscal',
  Financeiro: 'Financeiro',
  ReceituarioAgronomico: 'Receituário agronômico',
  Outro: 'Outro',
}
