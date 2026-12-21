import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'

import App from '@/App.vue'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const CHAVE = 'deskflow.sessao'

const acesso: AcessoResponse = {
  token: 'token-de-teste',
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
    const acessoNovo: AcessoResponse = { token: 'token-novo', nome: 'Bruno Lima', perfil: 'Agente' }

    await mudarSessaoEmOutraAba(acessoNovo)

    expect(sessao.acesso).toEqual(acessoNovo)
    expect(app.get('header').text()).toContain('Bruno Lima')
    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })
})
