import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'

import { cadastrar } from '@/api/auth'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import CadastroView from '@/views/CadastroView.vue'
import type { AcessoResponse, ProblemDetails } from '@/types/api'

vi.mock('@/api/auth')

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

// Imita o erro que as funções de api/ deixam passar. O Axios marca os seus com isAxiosError.
function erroDaApi(status: number, problema: ProblemDetails) {
  return { isAxiosError: true, response: { status, data: problema } }
}

// Fora do documento, o clique no botão não enviaria o formulário, e nenhum campo receberia o foco.
function montar() {
  return mount(CadastroView, { global: { plugins: [router] }, attachTo: document.body })
}

// Clica pelo próprio elemento, porque o trigger do Vue Test Utils ignora o botão desabilitado por conta dele.
async function clicarEmEnviar(tela: VueWrapper) {
  botao(tela).click()
  await flushPromises()
}

function botao(tela: VueWrapper): HTMLButtonElement {
  return tela.get<HTMLButtonElement>('button[type="submit"]').element
}

async function enviarCadastro() {
  const tela = montar()

  await tela.get('#nome').setValue('Ana Souza')
  await tela.get('#email').setValue('ana@empresa.com')
  await tela.get('#senha').setValue('senha-de-teste')
  await tela.get('form').trigger('submit')
  await flushPromises()

  return tela
}

describe('tela de cadastro', () => {
  enableAutoUnmount(afterEach)

  beforeEach(async () => {
    vi.mocked(cadastrar).mockReset()
    localStorage.clear()
    setActivePinia(createPinia())
    await router.push('/cadastro')
  })

  it('guarda a sessão e vai aos chamados quando a API aceita', async () => {
    vi.mocked(cadastrar).mockResolvedValue(acesso)

    await enviarCadastro()

    expect(cadastrar).toHaveBeenCalledWith({
      nome: 'Ana Souza',
      email: 'ana@empresa.com',
      senha: 'senha-de-teste',
    })
    expect(useSessaoStore().acesso).toEqual(acesso)
    expect(router.currentRoute.value.path).toBe('/tickets')
  })

  it('mostra os três erros de validação, cada um ao lado do seu campo', async () => {
    vi.mocked(cadastrar).mockRejectedValue(
      erroDaApi(400, {
        errors: {
          nome: ['O nome é obrigatório.'],
          email: ['O e-mail informado não é válido.'],
          senha: ['A senha deve ter de 8 a 100 caracteres.'],
        },
      }),
    )

    const tela = await enviarCadastro()

    expect(tela.get('#nome + .erro').text()).toBe('O nome é obrigatório.')
    expect(tela.get('#email + .erro').text()).toBe('O e-mail informado não é válido.')
    expect(tela.get('#senha + .erro').text()).toBe('A senha deve ter de 8 a 100 caracteres.')
    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(useSessaoStore().estaAutenticado).toBe(false)
  })

  it('mostra a mensagem da API e não guarda nada quando o e-mail já tem cadastro', async () => {
    vi.mocked(cadastrar).mockRejectedValue(erroDaApi(409, { detail: 'Este e-mail já está cadastrado.' }))

    const tela = await enviarCadastro()

    expect(tela.get('[role="alert"]').text()).toBe('Este e-mail já está cadastrado.')
    expect(useSessaoStore().estaAutenticado).toBe(false)
    expect(router.currentRoute.value.path).toBe('/cadastro')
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

    expect(tela.findAll('input').map((campo) => campo.attributes('autocomplete'))).toEqual(['name', 'email', 'new-password'])
  })

  it('mostra o tamanho aceito da senha antes do erro', () => {
    const tela = montar()

    expect(tela.get('#senha-dica').text()).toBe('De 8 a 100 caracteres.')
    expect(tela.get('#senha').attributes('aria-describedby')).toBe('senha-dica')
  })

  it('liga cada erro ao seu campo e leva o foco ao primeiro da tela, não ao primeiro da resposta', async () => {
    vi.mocked(cadastrar).mockRejectedValue(
      erroDaApi(400, {
        errors: {
          senha: ['A senha deve ter de 8 a 100 caracteres.'],
          email: ['O e-mail informado não é válido.'],
          nome: ['O nome é obrigatório.'],
        },
      }),
    )

    const tela = await enviarCadastro()

    for (const campo of ['nome', 'email', 'senha']) {
      expect(tela.get(`#${campo}`).attributes('aria-invalid')).toBe('true')
      expect(tela.get(`#${campo}`).attributes('aria-describedby')).toContain(tela.get(`#${campo} + .erro`).attributes('id'))
    }
    expect(document.activeElement?.id).toBe('nome')
  })

  it('pula o campo sem erro ao levar o foco', async () => {
    vi.mocked(cadastrar).mockRejectedValue(erroDaApi(400, { errors: { senha: ['A senha é obrigatória.'] } }))

    const tela = await enviarCadastro()

    expect(tela.get('#email').attributes('aria-invalid')).toBeUndefined()
    expect(document.activeElement?.id).toBe('senha')
  })

  it('faz uma chamada só com dois cliques seguidos, e o botão volta depois do erro', async () => {
    let recusar = () => {}
    vi.mocked(cadastrar).mockReturnValue(
      new Promise((_resolve, reject) => {
        recusar = () => reject({ isAxiosError: true })
      }),
    )
    const tela = montar()
    expect(botao(tela).textContent).toBe('Cadastrar')

    await clicarEmEnviar(tela)
    await clicarEmEnviar(tela)

    expect(cadastrar).toHaveBeenCalledTimes(1)
    expect(botao(tela).disabled).toBe(true)
    expect(botao(tela).textContent).toBe('Cadastrando...')

    recusar()
    await flushPromises()

    expect(botao(tela).disabled).toBe(false)
    expect(botao(tela).textContent).toBe('Cadastrar')
  })
})
