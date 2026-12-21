import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { flushPromises, mount } from '@vue/test-utils'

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

async function enviarCadastro() {
  const tela = mount(CadastroView, { global: { plugins: [router] } })

  await tela.get('#nome').setValue('Ana Souza')
  await tela.get('#email').setValue('ana@empresa.com')
  await tela.get('#senha').setValue('senha-de-teste')
  await tela.get('form').trigger('submit')
  await flushPromises()

  return tela
}

describe('tela de cadastro', () => {
  beforeEach(async () => {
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
})
