import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { flushPromises, mount } from '@vue/test-utils'

import { entrar } from '@/api/auth'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import LoginView from '@/views/LoginView.vue'
import type { AcessoResponse, ProblemDetails } from '@/types/api'

vi.mock('@/api/auth')

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

// Imita o erro que as funções de api/ deixam passar. O Axios marca os seus com isAxiosError, e só há response quando a API
// respondeu.
function erroDaApi(status: number, problema: ProblemDetails) {
  return { isAxiosError: true, response: { status, data: problema } }
}

const erroSemResposta = { isAxiosError: true }

async function enviarLogin() {
  const tela = mount(LoginView, { global: { plugins: [router] } })

  await tela.get('#email').setValue('ana@empresa.com')
  await tela.get('#senha').setValue('senha-de-teste')
  await tela.get('form').trigger('submit')
  await flushPromises()

  return tela
}

describe('tela de login', () => {
  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    await router.push('/login')
  })

  afterEach(() => {
    vi.restoreAllMocks()
  })

  it('guarda a sessão e vai aos chamados quando a API aceita', async () => {
    vi.mocked(entrar).mockResolvedValue(acesso)

    await enviarLogin()

    expect(entrar).toHaveBeenCalledWith({ email: 'ana@empresa.com', senha: 'senha-de-teste' })
    expect(useSessaoStore().acesso).toEqual(acesso)
    expect(router.currentRoute.value.path).toBe('/tickets')
  })

  it('volta à tela pedida depois de entrar', async () => {
    vi.mocked(entrar).mockResolvedValue(acesso)
    await router.push({ path: '/login', query: { redirect: '/tickets?pagina=2' } })

    await enviarLogin()

    expect(router.currentRoute.value.fullPath).toBe('/tickets?pagina=2')
  })

  it('leva aos chamados o cliente que entra a caminho do painel', async () => {
    vi.mocked(entrar).mockResolvedValue(acesso)
    await router.push({ path: '/login', query: { redirect: '/painel' } })

    await enviarLogin()

    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })

  it.each([
    { caso: 'é o endereço de outro site', redirect: 'https://exemplo.com' },
    { caso: 'é o endereço de outro site sem o protocolo', redirect: '//exemplo.com' },
    { caso: 'vem sem valor', redirect: null },
    { caso: 'vem repetido', redirect: ['/tickets?pagina=2', '/tickets?pagina=3'] },
  ])('vai aos chamados quando o redirect $caso', async ({ redirect }) => {
    vi.mocked(entrar).mockResolvedValue(acesso)
    await router.push({ path: '/login', query: { redirect } })
    // O endereço da tela não basta: o router leva a /tickets o que não conhece, e isso esconderia um destino aceito por engano.
    const push = vi.spyOn(router, 'push')

    await enviarLogin()

    expect(push).toHaveBeenCalledExactlyOnceWith('/tickets')
  })

  it('mostra a mensagem da API e não guarda nada quando o login está incorreto', async () => {
    vi.mocked(entrar).mockRejectedValue(erroDaApi(401, { detail: 'E-mail ou senha incorretos.' }))

    const tela = await enviarLogin()

    expect(tela.get('[role="alert"]').text()).toBe('E-mail ou senha incorretos.')
    expect(useSessaoStore().estaAutenticado).toBe(false)
    expect(router.currentRoute.value.path).toBe('/login')
  })

  it('mostra cada erro de validação ao lado do seu campo', async () => {
    vi.mocked(entrar).mockRejectedValue(
      erroDaApi(400, {
        errors: { email: ['O e-mail é obrigatório.'], senha: ['A senha é obrigatória.'] },
      }),
    )

    const tela = await enviarLogin()

    expect(tela.get('#email + .erro').text()).toBe('O e-mail é obrigatório.')
    expect(tela.get('#senha + .erro').text()).toBe('A senha é obrigatória.')
    expect(tela.find('[role="alert"]').exists()).toBe(false)
  })

  it('mostra uma mensagem própria quando a API não responde', async () => {
    vi.mocked(entrar).mockRejectedValue(erroSemResposta)

    const tela = await enviarLogin()

    expect(tela.get('[role="alert"]').text()).toBe(
      'Não foi possível falar com o servidor. Tente de novo em instantes.',
    )
    expect(useSessaoStore().estaAutenticado).toBe(false)
  })

  it('apaga o erro anterior ao tentar de novo', async () => {
    vi.mocked(entrar).mockRejectedValueOnce(erroDaApi(400, { errors: { email: ['O e-mail é obrigatório.'] } }))
    const tela = await enviarLogin()
    vi.mocked(entrar).mockRejectedValueOnce(erroDaApi(401, { detail: 'E-mail ou senha incorretos.' }))

    await tela.get('form').trigger('submit')
    await flushPromises()

    expect(tela.find('.erro').exists()).toBe(false)
    expect(tela.get('[role="alert"]').text()).toBe('E-mail ou senha incorretos.')
  })
})
