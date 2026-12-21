import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import type { AxiosResponse, InternalAxiosRequestConfig } from 'axios'

import { http } from '@/api/http'
import { useSessaoStore } from '@/stores/sessao'

const adapterOriginal = http.defaults.adapter

let requisicaoEnviada: InternalAxiosRequestConfig | undefined

// Faz o papel da API: guarda a requisição como sairia para a rede, já depois do interceptor.
async function adapterFalso(config: InternalAxiosRequestConfig): Promise<AxiosResponse> {
  requisicaoEnviada = config

  return { data: null, status: 200, statusText: 'OK', headers: {}, config }
}

describe('chamadas à API', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    requisicaoEnviada = undefined
    http.defaults.adapter = adapterFalso
  })

  afterEach(() => {
    http.defaults.adapter = adapterOriginal
  })

  it('leva o token no cabeçalho quando há sessão', async () => {
    useSessaoStore().entrar({ token: 'token-de-teste', nome: 'Ana Souza', perfil: 'Cliente' })

    await http.get('/api/tickets')

    expect(requisicaoEnviada?.headers.get('Authorization')).toBe('Bearer token-de-teste')
  })

  it('não leva o cabeçalho quando não há sessão', async () => {
    await http.get('/api/tickets')

    // Sem esta linha, o teste passaria mesmo que a requisição nem chegasse a sair.
    expect(requisicaoEnviada).toBeDefined()
    expect(requisicaoEnviada?.headers.has('Authorization')).toBe(false)
  })
})
