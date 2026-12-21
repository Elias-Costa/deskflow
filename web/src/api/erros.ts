import { isAxiosError } from 'axios'

import type { ProblemDetails } from '@/types/api'

// Fica em api/ para que as telas não precisem conhecer o Axios. Não devolve nada quando a API nem chegou a responder.
export function lerProblemDetails(erro: unknown): ProblemDetails | undefined {
  if (!isAxiosError<ProblemDetails>(erro)) {
    return undefined
  }

  return erro.response?.data
}
