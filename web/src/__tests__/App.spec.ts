import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'

import { listarTickets } from '@/api/tickets'
import App from '@/App.vue'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

vi.mock('@/api/tickets')

const CHAVE = 'deskflow.sessao'

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

function montarApp() {
  return mount(App, { global: { plugins: [router] } })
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

describe('sessão entre abas', () => {
  // Sem desmontar, o App de um teste continuaria ouvindo o evento disparado no seguinte.
  enableAutoUnmount(afterEach)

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
