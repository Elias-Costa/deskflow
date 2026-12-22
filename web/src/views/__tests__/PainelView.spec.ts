import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'
import { RouterView } from 'vue-router'

import { consultarPainel } from '@/api/painel'
import { listarTickets } from '@/api/tickets'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse, PainelResponse } from '@/types/api'

vi.mock('@/api/painel')
vi.mock('@/api/tickets')

const ana: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Agente',
}

const carla: AcessoResponse = {
  token: 'token-da-carla',
  id: '3b9f6d10-8e24-4c7a-a1f5-5d0c2e7b4a96',
  nome: 'Carla Mendes',
  perfil: 'Admin',
}

const bruno: AcessoResponse = {
  token: 'token-do-bruno',
  id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738',
  nome: 'Bruno Lima',
  perfil: 'Cliente',
}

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

const painelNovo: PainelResponse = {
  porStatus: painel.porStatus.map(({ status }) => ({ status, quantidade: 1 })),
  atrasados: 1,
}

// Monta a tela pela rota, e não direto, para conferir também que o endereço leva a ela.
async function abrirTela() {
  await router.push('/painel')
  const tela = mount(RouterView, { global: { plugins: [router] } })
  await flushPromises()

  return tela
}

// Deixa a próxima chamada sem resposta até o teste chamar uma das funções devolvidas.
function segurarProximaResposta() {
  let responder = (_painel: PainelResponse) => {}
  let recusar = (_erro: unknown) => {}
  vi.mocked(consultarPainel).mockReturnValueOnce(
    new Promise((resolve, reject) => {
      responder = resolve
      recusar = reject
    }),
  )

  return { responder, recusar }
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
    useSessaoStore().entrar(ana)
    vi.mocked(consultarPainel).mockReset()
    // Quem não pode ver o painel vai aos chamados, e a tela deles busca a lista ao abrir.
    vi.mocked(listarTickets).mockResolvedValue({ itens: [], total: 0, pagina: 1, tamanhoPagina: 20, totalPaginas: 0 })
  })

  it('avisa que está carregando só até a API responder', async () => {
    const { responder } = segurarProximaResposta()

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

  // O Resolvido tem zero no painel do teste, e o link dele existe do mesmo jeito.
  it.each([
    { nome: 'Ver chamados com status Aberto: 4', endereco: '/tickets?status=Aberto' },
    { nome: 'Ver chamados com status Em atendimento: 3', endereco: '/tickets?status=EmAtendimento' },
    { nome: 'Ver chamados com status Aguardando cliente: 2', endereco: '/tickets?status=AguardandoCliente' },
    { nome: 'Ver chamados com status Resolvido: 0', endereco: '/tickets?status=Resolvido' },
    { nome: 'Ver chamados com status Fechado: 12', endereco: '/tickets?status=Fechado' },
    { nome: 'Ver chamados atrasados: 5', endereco: '/tickets?somenteAtrasados=true' },
  ])('o link "$nome" abre $endereco', async ({ nome, endereco }) => {
    vi.mocked(consultarPainel).mockResolvedValue(painel)
    const tela = await abrirTela()

    await tela.get(`a[aria-label="${nome}"]`).trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.fullPath).toBe(endereco)
  })

  it('mantém o link de Atrasados quando não há nenhum', async () => {
    vi.mocked(consultarPainel).mockResolvedValue({ ...painel, atrasados: 0 })

    const tela = await abrirTela()

    expect(tela.get('.atrasados a').attributes('href')).toBe('/tickets?somenteAtrasados=true')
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

  it('busca os números de novo quando outro atendente entra, sem deixar os anteriores na tela', async () => {
    vi.mocked(consultarPainel).mockResolvedValueOnce(painel)
    const tela = await abrirTela()
    const { responder } = segurarProximaResposta()

    useSessaoStore().entrar(carla)
    await flushPromises()
    expect(consultarPainel).toHaveBeenCalledTimes(2)
    expect(tela.text()).toContain('Carregando painel...')
    expect(tela.find('dl').exists()).toBe(false)

    responder(painelNovo)
    await flushPromises()
    expect(lerNumeros(tela).map(([, numero]) => numero)).toEqual(['1', '1', '1', '1', '1', '1'])
    expect(router.currentRoute.value.fullPath).toBe('/painel')
  })

  it('apaga o erro da pessoa anterior quando outro atendente entra', async () => {
    vi.mocked(consultarPainel).mockRejectedValueOnce({ isAxiosError: true }).mockResolvedValueOnce(painelNovo)
    const tela = await abrirTela()

    useSessaoStore().entrar(carla)
    await flushPromises()

    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(tela.find('dl').exists()).toBe(true)
  })

  it('ignora os números pedidos pela pessoa anterior quando eles chegam depois da troca', async () => {
    const { responder } = segurarProximaResposta()
    vi.mocked(consultarPainel).mockResolvedValueOnce(painelNovo)
    const tela = await abrirTela()
    useSessaoStore().entrar(carla)
    await flushPromises()

    responder(painel)
    await flushPromises()

    expect(lerNumeros(tela).map(([, numero]) => numero)).toEqual(['1', '1', '1', '1', '1', '1'])
  })

  it('ignora o erro do pedido da pessoa anterior quando ele chega depois da troca', async () => {
    const { recusar } = segurarProximaResposta()
    vi.mocked(consultarPainel).mockResolvedValueOnce(painelNovo)
    const tela = await abrirTela()
    useSessaoStore().entrar(carla)
    await flushPromises()

    recusar({ isAxiosError: true })
    await flushPromises()

    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(tela.find('dl').exists()).toBe(true)
  })

  it.each([
    { caso: 'um cliente entra', acesso: bruno },
    {
      caso: 'a própria pessoa entra de novo e já não é atendente',
      acesso: { ...ana, token: 'token-novo', perfil: 'Cliente' as const },
    },
  ])('vai aos chamados, sem consultar o painel, quando $caso', async ({ acesso }) => {
    vi.mocked(consultarPainel).mockResolvedValueOnce(painel)
    const tela = await abrirTela()

    useSessaoStore().entrar(acesso)
    await flushPromises()

    // Só a chamada feita ao abrir a tela.
    expect(consultarPainel).toHaveBeenCalledOnce()
    expect(router.currentRoute.value.fullPath).toBe('/tickets')
    expect(tela.find('dl').exists()).toBe(false)
  })

  it('não busca nada nem troca de tela quando a pessoa sai', async () => {
    vi.mocked(consultarPainel).mockResolvedValueOnce(painel)
    await abrirTela()

    useSessaoStore().sair()
    await flushPromises()

    expect(consultarPainel).toHaveBeenCalledOnce()
    // Quem leva ao login é o Sair ou o App. Se a tela também trocasse o endereço, o login perderia a tela pedida.
    expect(router.currentRoute.value.fullPath).toBe('/painel')
  })
})
