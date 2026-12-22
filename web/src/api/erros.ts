import { isAxiosError } from 'axios'

import type { ProblemDetails } from '@/types/api'

export interface ErroDeFormulario {
  mensagem: string
  errosPorCampo: Record<string, string[]>
}

// Fica em api/ para que as telas não precisem conhecer o Axios.
export function lerErroDeFormulario(erro: unknown): ErroDeFormulario {
  const problema = isAxiosError<ProblemDetails>(erro) ? erro.response?.data : undefined

  if (problema?.errors) {
    return { mensagem: '', errosPorCampo: problema.errors }
  }

  return {
    // Não há detail quando a API nem chegou a responder.
    mensagem: problema?.detail ?? 'Não foi possível falar com o servidor. Tente de novo em instantes.',
    errosPorCampo: {},
  }
}

export function ehNaoEncontrado(erro: unknown): boolean {
  return isAxiosError(erro) && erro.response?.status === 404
}

export function ehConflito(erro: unknown): boolean {
  return isAxiosError(erro) && erro.response?.status === 409
}

export function ehRegraViolada(erro: unknown): boolean {
  return isAxiosError(erro) && erro.response?.status === 422
}
