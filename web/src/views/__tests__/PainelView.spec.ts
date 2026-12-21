import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'
import { RouterView } from 'vue-router'

import { consultarPainel } from '@/api/painel'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { PainelResponse } from '@/types/api'

vi.mock('@/api/painel')

const painel: PainelResponse = {
  porStatus: [
    { status: 'Aberto', quantidade: 4 },
    { status: 'EmAtendimento', quantidade: 3 },
    { status: 'AguardandoCliente', quantidade: 2 },
    { status: 'Resolvido', quantidade: 0 },
    { status: 'Fechado', quantidade: 12 },
  ],
  atrasados: 5,
}

// Monta a tela pela rota, e não direto, para conferir também que o endereço leva a ela.
async function abrirTela() {
  await router.push('/painel')
  const tela = mount(RouterView, { global: { plugins: [router] } })
  await flushPromises()

  return tela
}

// Em lista, e não em objeto, porque a ordem também importa.
function lerNumeros(tela: VueWrapper): string[][] {
  return tela.findAll('dl > div').map((dado) => [dado.get('dt').text(), dado.get('dd').text()])
}

describe('tela do painel', () => {
  // O router é o mesmo em todos os testes. Sem desmontar, a tela de um teste reagiria à troca de endereço do seguinte.
  enableAutoUnmount(afterEach)

  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    await router.push('/login')
    useSessaoStore().entrar({
      token: 'token-de-teste',
      id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
      nome: 'Ana Souza',
      perfil: 'Agente',
    })
    vi.mocked(consultarPainel).mockReset()
  })

  it('avisa que está carregando só até a API responder', async () => {
    let responder = (_painel: PainelResponse) => {}
    vi.mocked(consultarPainel).mockReturnValue(
      new Promise((resolve) => {
        responder = resolve
      }),
    )

    const tela = await abrirTela()
    expect(tela.text()).toContain('Carregando painel...')
    expect(tela.find('dl').exists()).toBe(false)

    responder(painel)
    await flushPromises()
    expect(tela.text()).not.toContain('Carregando')
    expect(tela.find('dl').exists()).toBe(true)
  })

  it('mostra a quantidade de cada status, na ordem da API, e os atrasados', async () => {
    vi.mocked(consultarPainel).mockResolvedValue(painel)

    const tela = await abrirTela()

    expect(consultarPainel).toHaveBeenCalledOnce()
    expect(lerNumeros(tela)).toEqual([
      ['Aberto', '4'],
      ['Em atendimento', '3'],
      ['Aguardando cliente', '2'],
      ['Resolvido', '0'],
      ['Fechado', '12'],
      ['Atrasados', '5'],
    ])
  })

  it('mostra zero em cada número quando não há nenhum chamado', async () => {
    vi.mocked(consultarPainel).mockResolvedValue({
      porStatus: painel.porStatus.map(({ status }) => ({ status, quantidade: 0 })),
      atrasados: 0,
    })

    const tela = await abrirTela()

    expect(lerNumeros(tela).map(([, numero]) => numero)).toEqual(['0', '0', '0', '0', '0', '0'])
  })

  it('mostra a mensagem da API, e nenhum número, quando ela recusa', async () => {
    // Imita o erro que as funções de api/ deixam passar. O Axios marca os seus com isAxiosError.
    vi.mocked(consultarPainel).mockRejectedValue({
      isAxiosError: true,
      response: { status: 403, data: { detail: 'Você não tem permissão para fazer isso.' } },
    })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe('Você não tem permissão para fazer isso.')
    expect(tela.text()).not.toContain('Carregando')
    expect(tela.find('dl').exists()).toBe(false)
  })

  it('mostra uma mensagem própria quando a API não responde', async () => {
    vi.mocked(consultarPainel).mockRejectedValue({ isAxiosError: true })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe(
      'Não foi possível falar com o servidor. Tente de novo em instantes.',
    )
  })
})
