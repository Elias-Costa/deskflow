import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'

import { consultarPainel } from '@/api/painel'
import { detalharTicket, listarTickets } from '@/api/tickets'
import { listarUsuarios } from '@/api/usuarios'
import App from '@/App.vue'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse, TicketResponse } from '@/types/api'

vi.mock('@/api/painel')
vi.mock('@/api/tickets')
vi.mock('@/api/usuarios')

const CHAVE = 'deskflow.sessao'

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

const ticket: TicketResponse = {
  id: 1,
  titulo: 'Nota fiscal não é emitida',
  descricao: 'O erro aparece ao salvar.',
  prioridade: 'Alta',
  modulo: 'Fiscal',
  status: 'Aberto',
  solicitante: { id: acesso.id, nome: acesso.nome },
  responsavel: null,
  abertoEm: '2026-12-21T12:00:00Z',
  prazo: '2026-12-22T12:00:00Z',
  resolvidoEm: null,
  atrasado: false,
  comentarios: [],
}

function montarApp() {
  // O jsdom, como o navegador, só dá foco ao que está no documento.
  return mount(App, { global: { plugins: [router] }, attachTo: document.body })
}

// O navegador muda o localStorage das outras abas e só depois avisa cada uma delas, com o evento storage.
async function mudarSessaoEmOutraAba(novoAcesso: AcessoResponse | null) {
  if (novoAcesso === null) {
    localStorage.removeItem(CHAVE)
  } else {
    localStorage.setItem(CHAVE, JSON.stringify(novoAcesso))
  }

  window.dispatchEvent(new StorageEvent('storage', { key: CHAVE }))
  await flushPromises()
}

// Sem desmontar, o App de um teste continuaria ouvindo o evento e as trocas de tela do seguinte.
enableAutoUnmount(afterEach)

describe('sessão entre abas', () => {
  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    // O App monta a tela de verdade, e a de chamados busca a lista ao abrir.
    vi.mocked(listarTickets).mockResolvedValue({ itens: [], total: 0, pagina: 1, tamanhoPagina: 20, totalPaginas: 0 })
    await router.push('/login')
  })

  it('leva ao login, com a tela atual, quando a pessoa sai em outra aba', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    await router.push('/tickets?pagina=2')
    const app = montarApp()

    await mudarSessaoEmOutraAba(null)

    expect(sessao.estaAutenticado).toBe(false)
    expect(app.find('header').exists()).toBe(false)
    expect(router.currentRoute.value.path).toBe('/login')
    expect(router.currentRoute.value.query.redirect).toBe('/tickets?pagina=2')
  })

  it('continua na tela pública quando a pessoa sai em outra aba', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    await router.push('/cadastro')
    montarApp()

    await mudarSessaoEmOutraAba(null)

    expect(sessao.estaAutenticado).toBe(false)
    expect(router.currentRoute.value.fullPath).toBe('/cadastro')
  })

  it('passa a usar a sessão de quem entrou em outra aba', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    await router.push('/tickets')
    const app = montarApp()
    const acessoNovo: AcessoResponse = {
      token: 'token-novo',
      id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738',
      nome: 'Bruno Lima',
      perfil: 'Agente',
    }

    await mudarSessaoEmOutraAba(acessoNovo)

    expect(sessao.acesso).toEqual(acessoNovo)
    expect(app.get('header').text()).toContain('Bruno Lima')
    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })
})

describe('foco ao trocar de tela', () => {
  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    vi.mocked(listarTickets).mockResolvedValue({ itens: [], total: 0, pagina: 1, tamanhoPagina: 20, totalPaginas: 0 })
    vi.mocked(detalharTicket).mockImplementation(async (id) => ({ ...ticket, id, titulo: `Chamado de teste ${id}` }))
    vi.mocked(consultarPainel).mockResolvedValue({ porStatus: [], atrasados: 0 })
    vi.mocked(listarUsuarios).mockResolvedValue([])
    await router.push('/login')
    useSessaoStore().entrar({ ...acesso, perfil: 'Admin' })
  })

  it.each([
    ['/tickets', 'Chamados'],
    ['/tickets/novo', 'Abrir chamado'],
    ['/tickets/1', 'Chamado de teste 1'],
    ['/painel', 'Painel'],
    ['/usuarios', 'Usuários'],
    ['/cadastro', 'Cadastrar-se'],
  ])('ao ir para %s, vai para o título %s', async (endereco, titulo) => {
    montarApp()

    await router.push(endereco)
    await flushPromises()

    expect(document.activeElement?.tagName).toBe('H1')
    expect(document.activeElement?.textContent).toBe(titulo)
  })

  it('vai para o título do login ao sair', async () => {
    await router.push('/tickets')
    const app = montarApp()

    await app.get('header button').trigger('click')
    await flushPromises()

    expect(document.activeElement?.tagName).toBe('H1')
    expect(document.activeElement?.textContent).toBe('Entrar')
  })

  it('espera o chamado no main e depois vai para o título, também de um chamado para outro', async () => {
    await router.push('/tickets/1')
    const app = montarApp()
    await flushPromises()
    app.get('h1').element.focus()
    let responder!: (detalhe: TicketResponse) => void
    vi.mocked(detalharTicket).mockReturnValueOnce(new Promise((resolve) => (responder = resolve)))

    await router.push('/tickets/2')
    await flushPromises()
    expect(document.activeElement?.tagName).toBe('MAIN')

    responder({ ...ticket, id: 2, titulo: 'Outro chamado' })
    await flushPromises()
    expect(document.activeElement?.tagName).toBe('H1')
    expect(document.activeElement?.textContent).toBe('Outro chamado')
  })

  it('não tira a pessoa do menu quando o chamado chega', async () => {
    const app = montarApp()
    let responder!: (detalhe: TicketResponse) => void
    vi.mocked(detalharTicket).mockReturnValueOnce(new Promise((resolve) => (responder = resolve)))
    await router.push('/tickets/1')
    await flushPromises()
    const itemDoMenu = app.get<HTMLElement>('nav a').element
    itemDoMenu.focus()

    responder(ticket)
    await flushPromises()

    expect(app.find('h1').exists()).toBe(true)
    expect(document.activeElement).toBe(itemDoMenu)
  })

  it('fica no main quando o chamado não pode ser mostrado', async () => {
    vi.mocked(detalharTicket).mockRejectedValueOnce(new Error('sem resposta'))
    montarApp()

    await router.push('/tickets/1')
    await flushPromises()

    expect(document.activeElement?.tagName).toBe('MAIN')
  })

  it.each(['/tickets?status=Aberto', '/tickets?pagina=2'])('continua onde está ao mudar só para %s', async (endereco) => {
    await router.push('/tickets')
    const app = montarApp()
    await flushPromises()
    const campo = app.get<HTMLElement>('main select').element
    campo.focus()

    await router.push(endereco)
    await flushPromises()

    expect(document.activeElement).toBe(campo)
  })
})
