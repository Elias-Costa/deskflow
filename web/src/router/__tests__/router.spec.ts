import { beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'

import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

describe('rotas', () => {
  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    // O router é o mesmo em todos os testes. Sem isto, cada um começaria na tela em que o anterior parou.
    await router.push('/login')
  })

  it('leva ao login, com a tela pedida, quem não tem sessão', async () => {
    await router.push('/tickets')

    expect(router.currentRoute.value.fullPath).toBe('/login?redirect=/tickets')
  })

  it('guarda também os parâmetros da tela pedida', async () => {
    await router.push('/tickets?pagina=2')

    expect(router.currentRoute.value.path).toBe('/login')
    expect(router.currentRoute.value.query.redirect).toBe('/tickets?pagina=2')
  })

  it('abre o cadastro sem sessão', async () => {
    await router.push('/cadastro')

    expect(router.currentRoute.value.fullPath).toBe('/cadastro')
  })

  it('abre a tela pedida quando há sessão', async () => {
    useSessaoStore().entrar(acesso)

    await router.push('/tickets')

    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })

  it('abre o chamado pelo número', async () => {
    useSessaoStore().entrar(acesso)

    await router.push('/tickets/7')

    expect(router.currentRoute.value.fullPath).toBe('/tickets/7')
  })

  it.each(['/nao-existe', '/tickets/abc', '/tickets/7a', '/tickets/-1', '/tickets/1.5'])(
    'leva o endereço desconhecido %s aos chamados',
    async (endereco) => {
      useSessaoStore().entrar(acesso)

      await router.push(endereco)

      expect(router.currentRoute.value.fullPath).toBe('/tickets')
    },
  )

  it('leva um endereço desconhecido ao login quando não há sessão', async () => {
    await router.push('/nao-existe')

    expect(router.currentRoute.value.fullPath).toBe('/login?redirect=/tickets')
  })

  it.each(['Agente', 'Admin'] as const)('abre o painel para o perfil %s', async (perfil) => {
    useSessaoStore().entrar({ ...acesso, perfil })

    await router.push('/painel')

    expect(router.currentRoute.value.fullPath).toBe('/painel')
  })

  it('leva aos chamados o cliente que pede o painel', async () => {
    useSessaoStore().entrar(acesso)

    await router.push('/painel')

    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })

  it('leva ao login quem pede o painel sem sessão', async () => {
    await router.push('/painel')

    expect(router.currentRoute.value.fullPath).toBe('/login?redirect=/painel')
  })

  it('abre os usuários para o admin', async () => {
    useSessaoStore().entrar({ ...acesso, perfil: 'Admin' })

    await router.push('/usuarios')

    expect(router.currentRoute.value.fullPath).toBe('/usuarios')
  })

  it.each(['Cliente', 'Agente'] as const)('leva aos chamados o perfil %s que pede os usuários', async (perfil) => {
    useSessaoStore().entrar({ ...acesso, perfil })

    await router.push('/usuarios')

    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })

  it('leva ao login quem pede os usuários sem sessão', async () => {
    await router.push('/usuarios')

    expect(router.currentRoute.value.fullPath).toBe('/login?redirect=/usuarios')
  })

  it('volta a exigir login depois de sair', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    await router.push('/tickets')

    sessao.sair()
    await router.push('/login')
    await router.push('/tickets')

    expect(router.currentRoute.value.fullPath).toBe('/login?redirect=/tickets')
  })
})

describe('título da aba', () => {
  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    await router.push('/login')
  })

  it.each([
    ['/tickets', 'Chamados | DeskFlow'],
    ['/tickets/novo', 'Abrir chamado | DeskFlow'],
    ['/tickets/11', 'Chamado 11 | DeskFlow'],
    ['/tickets/007', 'Chamado 7 | DeskFlow'],
    ['/painel', 'Painel | DeskFlow'],
    ['/usuarios', 'Usuários | DeskFlow'],
  ])('em %s é %s', async (endereco, titulo) => {
    useSessaoStore().entrar({ ...acesso, perfil: 'Admin' })

    await router.push(endereco)

    expect(document.title).toBe(titulo)
  })

  it('muda entre as telas públicas', async () => {
    await router.push('/cadastro')
    expect(document.title).toBe('Cadastrar-se | DeskFlow')

    await router.push('/login')
    expect(document.title).toBe('Entrar | DeskFlow')
  })

  it('acompanha o número ao ir de um chamado para outro', async () => {
    useSessaoStore().entrar(acesso)
    await router.push('/tickets/1')

    await router.push('/tickets/2')

    expect(document.title).toBe('Chamado 2 | DeskFlow')
  })

  it('é o da tela em que a pessoa parou quando a guarda leva a outra', async () => {
    await router.push('/tickets/1')

    expect(document.title).toBe('Entrar | DeskFlow')
  })
})
