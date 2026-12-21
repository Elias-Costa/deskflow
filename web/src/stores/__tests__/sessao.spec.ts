import { beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'

import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const CHAVE = 'deskflow.sessao'

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

// Um Pinia novo não conhece as stores do anterior, como acontece ao recarregar a página.
function recarregarPagina() {
  setActivePinia(createPinia())
}

describe('sessão', () => {
  beforeEach(() => {
    localStorage.clear()
    recarregarPagina()
  })

  it('começa sem ninguém autenticado quando não há nada guardado', () => {
    const sessao = useSessaoStore()

    expect(sessao.estaAutenticado).toBe(false)
    expect(sessao.acesso).toBeNull()
  })

  it('guarda a sessão no navegador ao entrar', () => {
    const sessao = useSessaoStore()

    sessao.entrar(acesso)

    expect(sessao.estaAutenticado).toBe(true)
    expect(sessao.acesso).toEqual(acesso)
    expect(JSON.parse(localStorage.getItem(CHAVE)!)).toEqual(acesso)
  })

  it('lê a sessão de volta ao recarregar a página', () => {
    useSessaoStore().entrar(acesso)

    recarregarPagina()
    const sessao = useSessaoStore()

    expect(sessao.estaAutenticado).toBe(true)
    expect(sessao.acesso).toEqual(acesso)
  })

  it('apaga a sessão da store e do navegador ao sair', () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)

    sessao.sair()

    expect(sessao.estaAutenticado).toBe(false)
    expect(sessao.acesso).toBeNull()
    expect(localStorage.getItem(CHAVE)).toBeNull()
  })

  it('trata um valor que não é JSON como falta de sessão', () => {
    localStorage.setItem(CHAVE, 'isto não é JSON')

    const sessao = useSessaoStore()

    expect(sessao.estaAutenticado).toBe(false)
    expect(sessao.acesso).toBeNull()
  })
})
