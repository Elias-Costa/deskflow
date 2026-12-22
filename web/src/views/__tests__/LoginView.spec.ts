import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'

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

// Fora do documento, o clique no botão não enviaria o formulário, e nenhum campo receberia o foco.
function montar() {
  return mount(LoginView, { global: { plugins: [router] }, attachTo: document.body })
}

// Clica pelo próprio elemento, porque o trigger do Vue Test Utils ignora o botão desabilitado por conta dele.
async function clicarEmEnviar(tela: VueWrapper) {
  botao(tela).click()
  await flushPromises()
}

function botao(tela: VueWrapper): HTMLButtonElement {
  return tela.get<HTMLButtonElement>('button[type="submit"]').element
}

async function enviarLogin() {
  const tela = montar()

  await tela.get('#email').setValue('ana@empresa.com')
  await tela.get('#senha').setValue('senha-de-teste')
  await tela.get('form').trigger('submit')
  await flushPromises()

  return tela
}

describe('tela de login', () => {
  enableAutoUnmount(afterEach)

  beforeEach(async () => {
    vi.mocked(entrar).mockReset()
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

  it('mostra o nome do sistema só sem sessão, porque com ela o nome está no cabeçalho', async () => {
    const tela = montar()
    expect(tela.get('.nome-do-sistema').text()).toBe('DeskFlow')

    useSessaoStore().entrar(acesso)
    await flushPromises()

    expect(tela.find('.nome-do-sistema').exists()).toBe(false)
  })

  it('diz ao navegador o que é cada campo', () => {
    const tela = montar()

    expect(tela.findAll('input').map((campo) => campo.attributes('autocomplete'))).toEqual(['username', 'current-password'])
  })

  it('liga cada erro ao seu campo e leva o foco ao primeiro da tela, não ao primeiro da resposta', async () => {
    vi.mocked(entrar).mockRejectedValue(
      erroDaApi(400, {
        errors: {
          senha: ['A senha é obrigatória.'],
          email: ['O e-mail é obrigatório.'],
        },
      }),
    )

    const tela = await enviarLogin()

    for (const campo of ['email', 'senha']) {
      expect(tela.get(`#${campo}`).attributes('aria-invalid')).toBe('true')
      expect(tela.get(`#${campo}`).attributes('aria-describedby')).toContain(tela.get(`#${campo} + .erro`).attributes('id'))
    }
    expect(document.activeElement?.id).toBe('email')
  })

  it('pula o campo sem erro ao levar o foco', async () => {
    vi.mocked(entrar).mockRejectedValue(erroDaApi(400, { errors: { senha: ['A senha é obrigatória.'] } }))

    const tela = await enviarLogin()

    expect(tela.get('#email').attributes('aria-invalid')).toBeUndefined()
    expect(document.activeElement?.id).toBe('senha')
  })

  it('faz uma chamada só com dois cliques seguidos, e o botão volta depois do erro', async () => {
    let recusar = () => {}
    vi.mocked(entrar).mockReturnValue(
      new Promise((_resolve, reject) => {
        recusar = () => reject({ isAxiosError: true })
      }),
    )
    const tela = montar()
    expect(botao(tela).textContent).toBe('Entrar')

    await clicarEmEnviar(tela)
    await clicarEmEnviar(tela)

    expect(entrar).toHaveBeenCalledTimes(1)
    expect(botao(tela).disabled).toBe(true)
    expect(botao(tela).textContent).toBe('Entrando...')

    recusar()
    await flushPromises()

    expect(botao(tela).disabled).toBe(false)
    expect(botao(tela).textContent).toBe('Entrar')
  })
})
