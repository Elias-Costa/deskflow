import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { DOMWrapper, VueWrapper } from '@vue/test-utils'

import { listarTickets } from '@/api/tickets'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import TicketsView from '@/views/TicketsView.vue'
import type { FiltrosDeTickets, ListaDeTicketsResponse, Perfil, TicketResumoResponse } from '@/types/api'

vi.mock('@/api/tickets')

const ticket: TicketResumoResponse = {
  id: 7,
  titulo: 'Nota fiscal de sementes rejeitada',
  status: 'EmAtendimento',
  prioridade: 'Critica',
  solicitante: { id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738', nome: 'Bruno Lima' },
  responsavel: { id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10', nome: 'Ana Souza' },
  prazo: '2026-12-21T17:30:00+00:00',
  atrasado: false,
}

function listaCom(...itens: TicketResumoResponse[]): ListaDeTicketsResponse {
  return { itens, total: itens.length, pagina: 1, tamanhoPagina: 20, totalPaginas: itens.length === 0 ? 0 : 1 }
}

function entrarComo(perfil: Perfil) {
  useSessaoStore().entrar({
    token: 'token-de-teste',
    id: '3b9f6d10-8e24-4c7a-a1f5-5d0c2e7b4a96',
    nome: 'Carla Mendes',
    perfil,
  })
}

function entrarComoOutraPessoa() {
  useSessaoStore().entrar({
    token: 'token-de-outra-pessoa',
    id: 'c4a81e57-2f90-4d36-8b7e-6e1d9a3f5c02',
    nome: 'Diego Rocha',
    perfil: 'Cliente',
  })
}

async function abrirTela(endereco = '/tickets') {
  await router.push(endereco)
  const tela = mount(TicketsView, { global: { plugins: [router] } })
  await flushPromises()

  return tela
}

// Responde como a API, que além da última página manda a lista vazia com o total de páginas certo. O número de cada chamado é o
// da sua página, para o teste saber qual delas está na tela.
function responderComPaginas(totalPaginas: number) {
  vi.mocked(listarTickets).mockImplementation(async (pagina) => ({
    itens: pagina > totalPaginas ? [] : [{ ...ticket, id: pagina }],
    total: totalPaginas * 20,
    pagina,
    tamanhoPagina: 20,
    totalPaginas,
  }))
}

function paginasPedidas(): number[] {
  return vi.mocked(listarTickets).mock.calls.map(([pagina]) => pagina)
}

function ultimosFiltrosPedidos(): FiltrosDeTickets | undefined {
  return vi.mocked(listarTickets).mock.lastCall?.[1]
}

async function filtrarPor(tela: VueWrapper, campo: keyof FiltrosDeTickets, valor: string | boolean) {
  await tela.get(`#${campo}`).setValue(valor)
  await flushPromises()
}

function valorDaLista(tela: VueWrapper, campo: 'status' | 'prioridade' | 'modulo'): string {
  return tela.get<HTMLSelectElement>(`#${campo}`).element.value
}

function somenteAtrasadosMarcado(tela: VueWrapper): boolean {
  return tela.get<HTMLInputElement>('#somenteAtrasados').element.checked
}

function textoDaBusca(tela: VueWrapper): string {
  return tela.get<HTMLInputElement>('#busca').element.value
}

async function buscarPor(tela: VueWrapper, texto: string) {
  await tela.get('#busca').setValue(texto)
  await tela.get('form').trigger('submit')
  await flushPromises()
}

function numerosNaTela(tela: VueWrapper): string[] {
  return tela.findAll('[data-nome="Número"]').map((celula) => celula.text())
}

async function clicarEm(tela: VueWrapper, texto: string) {
  await tela
    .findAll('button')
    .find((botao) => botao.text() === texto)!
    .trigger('click')
  await flushPromises()
}

function botoesDeLimpar(tela: VueWrapper) {
  return tela.findAll('button').filter((botao) => botao.text() === 'Limpar filtros')
}

// Lê cada célula junto com o nome que aparece ao lado dela em tela estreita, onde o cabeçalho da tabela some.
function lerLinha(linha: DOMWrapper<Element>): Record<string, string> {
  return Object.fromEntries(
    linha.findAll('td').map((celula) => [celula.attributes('data-nome') ?? '', celula.text()]),
  )
}

describe('tela de chamados', () => {
  // O router é o mesmo em todos os testes. Sem desmontar, a tela de um teste buscaria a lista de novo a cada página do seguinte.
  enableAutoUnmount(afterEach)

  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    entrarComo('Cliente')
    vi.mocked(listarTickets).mockReset()
  })

  it('avisa que está carregando só até a API responder', async () => {
    let responder = (_lista: ListaDeTicketsResponse) => {}
    vi.mocked(listarTickets).mockReturnValue(
      new Promise((resolve) => {
        responder = resolve
      }),
    )

    const tela = await abrirTela()
    expect(tela.text()).toContain('Carregando')
    expect(tela.text()).not.toContain('Nenhum chamado')

    responder(listaCom(ticket))
    await flushPromises()
    expect(tela.text()).not.toContain('Carregando')
    expect(tela.find('table').exists()).toBe(true)
  })

  it('avisa que não há nenhum chamado quando a lista vem vazia', async () => {
    vi.mocked(listarTickets).mockResolvedValue(listaCom())

    const tela = await abrirTela()

    expect(tela.text()).toContain('Nenhum chamado encontrado.')
    expect(tela.find('table').exists()).toBe(false)
  })

  it('mostra a mensagem da API quando ela responde com erro', async () => {
    vi.mocked(listarTickets).mockRejectedValue({
      isAxiosError: true,
      response: { status: 500, data: { detail: 'Ocorreu um erro inesperado.' } },
    })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe('Ocorreu um erro inesperado.')
    expect(tela.text()).not.toContain('Carregando')
    expect(tela.text()).not.toContain('Nenhum chamado')
  })

  it('mostra uma mensagem própria quando a API não responde', async () => {
    vi.mocked(listarTickets).mockRejectedValue({ isAxiosError: true })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe(
      'Não foi possível falar com o servidor. Tente de novo em instantes.',
    )
  })

  it('mostra os dados de cada chamado, na ordem em que a API manda', async () => {
    vi.mocked(listarTickets).mockResolvedValue(
      listaCom(ticket, { ...ticket, id: 3, titulo: 'Dúvida sobre estoque', status: 'Aberto', prioridade: 'Media' }),
    )

    const tela = await abrirTela()
    const linhas = tela.findAll('tbody tr').map(lerLinha)

    expect(linhas).toEqual([
      {
        Número: '7',
        Título: 'Nota fiscal de sementes rejeitada',
        Status: 'Em atendimento',
        Prioridade: 'Crítica',
        Responsável: 'Ana Souza',
        Prazo: '21/12/2026, 14:30',
      },
      {
        Número: '3',
        Título: 'Dúvida sobre estoque',
        Status: 'Aberto',
        Prioridade: 'Média',
        Responsável: 'Ana Souza',
        Prazo: '21/12/2026, 14:30',
      },
    ])
  })

  it('leva cada chamado à tela dele, pelo título', async () => {
    vi.mocked(listarTickets).mockResolvedValue(listaCom(ticket, { ...ticket, id: 3, titulo: 'Dúvida sobre estoque' }))

    const tela = await abrirTela()
    const links = tela.findAll('tbody a').map((link) => [link.text(), link.attributes('href')])

    expect(links).toEqual([
      ['Nota fiscal de sementes rejeitada', '/tickets/7'],
      ['Dúvida sobre estoque', '/tickets/3'],
    ])
  })

  it('leva à tela de abrir chamado, mesmo sem nenhum na lista', async () => {
    vi.mocked(listarTickets).mockResolvedValue(listaCom())

    const tela = await abrirTela()

    expect(tela.get('a[href="/tickets/novo"]').text()).toBe('Abrir chamado')
  })

  it('diz que o chamado está sem responsável quando ninguém o assumiu', async () => {
    vi.mocked(listarTickets).mockResolvedValue(listaCom({ ...ticket, responsavel: null }))

    const tela = await abrirTela()

    expect(tela.get('[data-nome="Responsável"]').text()).toBe('Sem responsável')
  })

  it('marca só o chamado atrasado', async () => {
    vi.mocked(listarTickets).mockResolvedValue(listaCom({ ...ticket, atrasado: true }, { ...ticket, id: 3 }))

    const tela = await abrirTela()
    const [atrasado, noPrazo] = tela.findAll('tbody tr')

    expect(atrasado?.text()).toContain('Atrasado')
    expect(noPrazo?.text()).not.toContain('Atrasado')
  })

  it.each<Perfil>(['Agente', 'Admin'])('mostra o solicitante a quem é %s', async (perfil) => {
    entrarComo(perfil)
    vi.mocked(listarTickets).mockResolvedValue(listaCom(ticket))

    const tela = await abrirTela()

    expect(tela.get('[data-nome="Solicitante"]').text()).toBe('Bruno Lima')
  })

  it.each<Perfil>(['Cliente', 'Agente'])('dá a cada célula o nome da sua coluna para quem é %s', async (perfil) => {
    entrarComo(perfil)
    vi.mocked(listarTickets).mockResolvedValue(listaCom(ticket))

    const tela = await abrirTela()
    const colunas = tela.findAll('thead th').map((coluna) => coluna.text())
    const nomes = tela.findAll('tbody td').map((celula) => celula.attributes('data-nome'))

    expect(nomes).toEqual(colunas)
    expect(colunas.includes('Solicitante')).toBe(perfil !== 'Cliente')
  })

  it('pede a primeira página quando a URL não diz qual', async () => {
    responderComPaginas(3)

    const tela = await abrirTela('/tickets')

    expect(paginasPedidas()).toEqual([1])
    expect(tela.text()).toContain('Página 1 de 3')
  })

  it('abre direto na página que está na URL', async () => {
    responderComPaginas(3)

    const tela = await abrirTela('/tickets?pagina=2')

    expect(paginasPedidas()).toEqual([2])
    expect(numerosNaTela(tela)).toEqual(['2'])
    expect(tela.text()).toContain('Página 2 de 3')
  })

  it('muda a URL e troca a lista ao ir para a próxima página e voltar', async () => {
    responderComPaginas(3)
    const tela = await abrirTela()

    await clicarEm(tela, 'Próxima')
    expect(router.currentRoute.value.fullPath).toBe('/tickets?pagina=2')
    expect(numerosNaTela(tela)).toEqual(['2'])

    await clicarEm(tela, 'Anterior')
    expect(router.currentRoute.value.fullPath).toBe('/tickets?pagina=1')
    expect(numerosNaTela(tela)).toEqual(['1'])
    expect(paginasPedidas()).toEqual([1, 2, 1])
  })

  it('volta à página anterior da lista com o Voltar do navegador', async () => {
    responderComPaginas(3)
    const tela = await abrirTela('/tickets?pagina=2')
    await clicarEm(tela, 'Próxima')

    router.back()

    await vi.waitFor(() => expect(numerosNaTela(tela)).toEqual(['2']))
    expect(router.currentRoute.value.fullPath).toBe('/tickets?pagina=2')
  })

  it.each([
    { caso: 'é um texto', query: 'pagina=abc' },
    { caso: 'é zero', query: 'pagina=0' },
    { caso: 'é negativa', query: 'pagina=-1' },
    { caso: 'não é um número inteiro', query: 'pagina=1.5' },
    { caso: 'vem sem valor', query: 'pagina' },
    { caso: 'vem repetida', query: 'pagina=2&pagina=3' },
  ])('pede a primeira página quando a da URL $caso', async ({ query }) => {
    responderComPaginas(3)

    await abrirTela(`/tickets?${query}`)

    expect(paginasPedidas()).toEqual([1])
  })

  it('vai para a última página quando a da URL passa dela', async () => {
    responderComPaginas(3)

    const tela = await abrirTela('/tickets?pagina=99')

    expect(paginasPedidas()).toEqual([99, 3])
    expect(router.currentRoute.value.fullPath).toBe('/tickets?pagina=3')
    expect(numerosNaTela(tela)).toEqual(['3'])
  })

  it('não pede à API um número de página que ela recusaria por ser grande demais', async () => {
    responderComPaginas(3)

    await abrirTela('/tickets?pagina=99999999999')

    expect(paginasPedidas()).toEqual([2_147_483_647, 3])
  })

  it('não guarda no histórico do navegador a página que não existe', async () => {
    responderComPaginas(3)
    const tela = await abrirTela('/tickets?pagina=2')
    await router.push('/tickets?pagina=99')
    await flushPromises()
    expect(numerosNaTela(tela)).toEqual(['3'])

    router.back()

    await vi.waitFor(() => expect(numerosNaTela(tela)).toEqual(['2']))
  })

  it('mostra o vazio, sem pedir a página 0 nem mostrar a paginação, quando não há nenhum chamado', async () => {
    responderComPaginas(0)

    const tela = await abrirTela('/tickets?pagina=2')

    expect(paginasPedidas()).toEqual([2])
    expect(tela.text()).toContain('Nenhum chamado encontrado.')
    expect(tela.find('nav').exists()).toBe(false)
  })

  it('apaga o erro anterior ao mudar de página', async () => {
    responderComPaginas(3)
    const tela = await abrirTela()
    vi.mocked(listarTickets).mockRejectedValueOnce({ isAxiosError: true })
    await clicarEm(tela, 'Próxima')
    expect(tela.find('[role="alert"]').exists()).toBe(true)

    await clicarEm(tela, 'Próxima')

    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(numerosNaTela(tela)).toEqual(['3'])
  })

  it('busca a lista de novo quando outra pessoa entra, sem deixar a anterior na tela', async () => {
    responderComPaginas(3)
    const tela = await abrirTela()
    let responder = (_lista: ListaDeTicketsResponse) => {}
    vi.mocked(listarTickets).mockReturnValueOnce(
      new Promise((resolve) => {
        responder = resolve
      }),
    )

    entrarComoOutraPessoa()
    await flushPromises()
    expect(paginasPedidas()).toEqual([1, 1])
    expect(tela.text()).toContain('Carregando')
    expect(tela.find('table').exists()).toBe(false)
    expect(tela.find('nav').exists()).toBe(false)

    responder(listaCom({ ...ticket, id: 42 }))
    await flushPromises()
    expect(numerosNaTela(tela)).toEqual(['42'])
  })

  it('busca a lista de novo quando a própria pessoa entra com outro perfil, sem deixar a anterior na tela', async () => {
    entrarComo('Agente')
    responderComPaginas(3)
    const tela = await abrirTela()
    let responder = (_lista: ListaDeTicketsResponse) => {}
    vi.mocked(listarTickets).mockReturnValueOnce(
      new Promise((resolve) => {
        responder = resolve
      }),
    )

    entrarComo('Cliente')
    await flushPromises()
    expect(paginasPedidas()).toEqual([1, 1])
    expect(tela.find('table').exists()).toBe(false)
    expect(tela.find('nav').exists()).toBe(false)

    responder(listaCom({ ...ticket, id: 42 }))
    await flushPromises()
    expect(numerosNaTela(tela)).toEqual(['42'])
  })

  it('ignora a lista da pessoa anterior quando ela chega depois da troca', async () => {
    let responderAtrasada = (_lista: ListaDeTicketsResponse) => {}
    vi.mocked(listarTickets)
      .mockReturnValueOnce(
        new Promise((resolve) => {
          responderAtrasada = resolve
        }),
      )
      .mockResolvedValueOnce(listaCom({ ...ticket, id: 42 }))
    const tela = await abrirTela()
    entrarComoOutraPessoa()
    await flushPromises()

    responderAtrasada(listaCom(ticket))
    await flushPromises()

    expect(numerosNaTela(tela)).toEqual(['42'])
  })

  it('não busca a lista de novo quando a pessoa sai', async () => {
    responderComPaginas(3)
    await abrirTela()

    useSessaoStore().sair()
    await flushPromises()

    expect(paginasPedidas()).toEqual([1])
  })

  it('pede a lista sem filtro quando a URL não traz nenhum', async () => {
    responderComPaginas(1)

    await abrirTela('/tickets')

    expect(ultimosFiltrosPedidos()).toEqual({ somenteAtrasados: false })
  })

  it.each<{ campo: keyof FiltrosDeTickets; valor: string | boolean; filtros: FiltrosDeTickets }>([
    { campo: 'status', valor: 'EmAtendimento', filtros: { status: 'EmAtendimento', somenteAtrasados: false } },
    { campo: 'prioridade', valor: 'Critica', filtros: { prioridade: 'Critica', somenteAtrasados: false } },
    {
      campo: 'modulo',
      valor: 'ReceituarioAgronomico',
      filtros: { modulo: 'ReceituarioAgronomico', somenteAtrasados: false },
    },
    { campo: 'somenteAtrasados', valor: true, filtros: { somenteAtrasados: true } },
  ])('filtra por $campo assim que ele muda', async ({ campo, valor, filtros }) => {
    responderComPaginas(1)
    const tela = await abrirTela()

    await filtrarPor(tela, campo, valor)

    expect(paginasPedidas()).toEqual([1, 1])
    expect(ultimosFiltrosPedidos()).toEqual(filtros)
    expect(router.currentRoute.value.fullPath).toBe(`/tickets?${campo}=${valor}`)
  })

  it('soma os filtros e tira da URL só o que a pessoa limpa', async () => {
    responderComPaginas(1)
    const tela = await abrirTela()

    await filtrarPor(tela, 'status', 'Aberto')
    await filtrarPor(tela, 'prioridade', 'Alta')
    await filtrarPor(tela, 'modulo', 'Fiscal')
    await filtrarPor(tela, 'somenteAtrasados', true)
    expect(ultimosFiltrosPedidos()).toEqual({
      status: 'Aberto',
      prioridade: 'Alta',
      modulo: 'Fiscal',
      somenteAtrasados: true,
    })

    await filtrarPor(tela, 'status', '')
    await filtrarPor(tela, 'somenteAtrasados', false)
    expect(ultimosFiltrosPedidos()).toEqual({ prioridade: 'Alta', modulo: 'Fiscal', somenteAtrasados: false })
    expect(router.currentRoute.value.query).toEqual({ prioridade: 'Alta', modulo: 'Fiscal' })
  })

  it('volta à primeira página, com um pedido só, ao mudar um filtro', async () => {
    responderComPaginas(3)
    const tela = await abrirTela('/tickets?pagina=3')

    await filtrarPor(tela, 'status', 'Aberto')

    expect(paginasPedidas()).toEqual([3, 1])
    expect(router.currentRoute.value.fullPath).toBe('/tickets?status=Aberto')
  })

  it('mantém os filtros ao mudar de página', async () => {
    responderComPaginas(3)
    const tela = await abrirTela('/tickets?status=Aberto&somenteAtrasados=true')

    await clicarEm(tela, 'Próxima')

    expect(paginasPedidas()).toEqual([1, 2])
    expect(ultimosFiltrosPedidos()).toEqual({ status: 'Aberto', somenteAtrasados: true })
    expect(router.currentRoute.value.query).toEqual({ status: 'Aberto', somenteAtrasados: 'true', pagina: '2' })
  })

  it('mantém os filtros ao ir para a última página quando a da URL passa dela', async () => {
    responderComPaginas(3)

    await abrirTela('/tickets?status=Aberto&pagina=99')

    expect(paginasPedidas()).toEqual([99, 3])
    expect(ultimosFiltrosPedidos()).toEqual({ status: 'Aberto', somenteAtrasados: false })
    expect(router.currentRoute.value.query).toEqual({ status: 'Aberto', pagina: '3' })
  })

  it('abre com os filtros que estão na URL', async () => {
    responderComPaginas(1)

    const tela = await abrirTela('/tickets?status=Resolvido&prioridade=Media&modulo=Outro&somenteAtrasados=true')

    expect(ultimosFiltrosPedidos()).toEqual({
      status: 'Resolvido',
      prioridade: 'Media',
      modulo: 'Outro',
      somenteAtrasados: true,
    })
    expect(valorDaLista(tela, 'status')).toBe('Resolvido')
    expect(valorDaLista(tela, 'prioridade')).toBe('Media')
    expect(valorDaLista(tela, 'modulo')).toBe('Outro')
    expect(somenteAtrasadosMarcado(tela)).toBe(true)
  })

  it.each([
    { caso: 'o status não existe', query: 'status=abc' },
    { caso: 'o status vem em minúsculas', query: 'status=aberto' },
    { caso: 'o status vem vazio', query: 'status=' },
    { caso: 'o status vem sem valor', query: 'status' },
    { caso: 'o status vem repetido', query: 'status=Aberto&status=Fechado' },
    { caso: 'o status tem o nome de algo que todo objeto do JavaScript tem', query: 'status=constructor' },
    { caso: 'a prioridade não existe', query: 'prioridade=Urgente' },
    { caso: 'o módulo não existe', query: 'modulo=Compras' },
    { caso: 'o somente atrasados não é true', query: 'somenteAtrasados=abc' },
    { caso: 'o somente atrasados vem repetido', query: 'somenteAtrasados=true&somenteAtrasados=true' },
  ])('ignora o filtro da URL quando $caso', async ({ query }) => {
    responderComPaginas(1)

    const tela = await abrirTela(`/tickets?${query}`)

    expect(ultimosFiltrosPedidos()).toEqual({ somenteAtrasados: false })
    expect(valorDaLista(tela, 'status')).toBe('')
    expect(valorDaLista(tela, 'prioridade')).toBe('')
    expect(valorDaLista(tela, 'modulo')).toBe('')
    expect(somenteAtrasadosMarcado(tela)).toBe(false)
  })

  it('fica com a lista do último filtro quando a do anterior chega depois', async () => {
    responderComPaginas(1)
    const tela = await abrirTela()
    let responderAtrasada = (_lista: ListaDeTicketsResponse) => {}
    vi.mocked(listarTickets)
      .mockReturnValueOnce(
        new Promise((resolve) => {
          responderAtrasada = resolve
        }),
      )
      .mockResolvedValueOnce(listaCom({ ...ticket, id: 42 }))
    await filtrarPor(tela, 'status', 'Aberto')
    await filtrarPor(tela, 'prioridade', 'Alta')

    responderAtrasada(listaCom(ticket))
    await flushPromises()

    expect(ultimosFiltrosPedidos()).toEqual({ status: 'Aberto', prioridade: 'Alta', somenteAtrasados: false })
    expect(numerosNaTela(tela)).toEqual(['42'])
  })

  it('devolve os campos ao filtro anterior com o Voltar do navegador', async () => {
    responderComPaginas(1)
    const tela = await abrirTela('/tickets?status=Aberto')
    await filtrarPor(tela, 'status', 'Fechado')

    router.back()

    await vi.waitFor(() => expect(valorDaLista(tela, 'status')).toBe('Aberto'))
    expect(ultimosFiltrosPedidos()).toEqual({ status: 'Aberto', somenteAtrasados: false })
  })

  it('deixa os filtros na tela quando nenhum chamado atende a eles', async () => {
    responderComPaginas(0)

    const tela = await abrirTela('/tickets?status=Fechado')

    expect(tela.text()).toContain('Nenhum chamado encontrado.')
    expect(valorDaLista(tela, 'status')).toBe('Fechado')
  })

  it.each(['status=Aberto', 'prioridade=Alta', 'modulo=Fiscal', 'busca=nota', 'somenteAtrasados=true'])(
    'mostra o botão de limpar com %s na URL',
    async (query) => {
      responderComPaginas(1)

      const tela = await abrirTela(`/tickets?${query}`)

      expect(botoesDeLimpar(tela)).toHaveLength(1)
    },
  )

  it.each(['/tickets', '/tickets?pagina=2', '/tickets?status=abc'])(
    'não mostra o botão de limpar em %s, que não tem filtro ativo',
    async (endereco) => {
      responderComPaginas(3)

      const tela = await abrirTela(endereco)

      expect(botoesDeLimpar(tela)).toHaveLength(0)
    },
  )

  it('limpa a busca e os filtros de uma vez, com um pedido só, e volta à primeira página', async () => {
    responderComPaginas(3)
    const tela = await abrirTela(
      '/tickets?busca=nota&status=Aberto&prioridade=Alta&modulo=Fiscal&somenteAtrasados=true&pagina=2',
    )

    await clicarEm(tela, 'Limpar filtros')

    expect(router.currentRoute.value.fullPath).toBe('/tickets')
    expect(paginasPedidas()).toEqual([2, 1])
    expect(ultimosFiltrosPedidos()).toEqual({ somenteAtrasados: false })
    expect(textoDaBusca(tela)).toBe('')
    expect(valorDaLista(tela, 'status')).toBe('')
    expect(valorDaLista(tela, 'prioridade')).toBe('')
    expect(valorDaLista(tela, 'modulo')).toBe('')
    expect(somenteAtrasadosMarcado(tela)).toBe(false)
    expect(botoesDeLimpar(tela)).toHaveLength(0)
  })

  it('limpa também o texto digitado que ainda não virou busca', async () => {
    responderComPaginas(1)
    const tela = await abrirTela('/tickets?status=Aberto')
    await tela.get('#busca').setValue('nota')

    await clicarEm(tela, 'Limpar filtros')

    expect(textoDaBusca(tela)).toBe('')
  })

  it('leva o foco ao título ao limpar, porque o botão some', async () => {
    responderComPaginas(1)
    await router.push('/tickets?status=Aberto')
    // Fora do documento, nenhum elemento recebe foco.
    const tela = mount(TicketsView, { global: { plugins: [router] }, attachTo: document.body })
    await flushPromises()

    await clicarEm(tela, 'Limpar filtros')

    expect(document.activeElement).toBe(tela.get('h1').element)
  })

  it('oferece limpar também junto do aviso de lista vazia, só quando há filtro', async () => {
    responderComPaginas(0)
    const tela = await abrirTela('/tickets?status=Fechado')
    const [, juntoDoAviso] = botoesDeLimpar(tela)
    expect(botoesDeLimpar(tela)).toHaveLength(2)

    await juntoDoAviso!.trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.fullPath).toBe('/tickets')
    expect(tela.text()).toContain('Nenhum chamado encontrado.')
    expect(botoesDeLimpar(tela)).toHaveLength(0)
  })

  it('avisa a carga e o vazio no mesmo elemento, que continua na tela sem texto', async () => {
    responderComPaginas(1)
    const tela = await abrirTela()
    const aviso = tela.get('[role="status"]')
    expect(aviso.text()).toBe('')
    let responder = (_lista: ListaDeTicketsResponse) => {}
    vi.mocked(listarTickets).mockReturnValueOnce(
      new Promise((resolve) => {
        responder = resolve
      }),
    )

    await filtrarPor(tela, 'status', 'Fechado')
    expect(aviso.text()).toBe('Carregando chamados...')

    responder(listaCom())
    await flushPromises()
    expect(aviso.text()).toBe('Nenhum chamado encontrado.')
    expect(tela.get('[role="status"]').element).toBe(aviso.element)
  })

  it('não chama a API enquanto a pessoa digita a busca', async () => {
    responderComPaginas(1)
    const tela = await abrirTela()

    await tela.get('#busca').setValue('nota')
    await flushPromises()

    expect(paginasPedidas()).toEqual([1])
    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })

  it('busca ao enviar, com os outros filtros e na primeira página', async () => {
    responderComPaginas(3)
    const tela = await abrirTela('/tickets?status=Aberto&somenteAtrasados=true&pagina=3')

    await buscarPor(tela, 'nota fiscal')

    expect(paginasPedidas()).toEqual([3, 1])
    expect(ultimosFiltrosPedidos()).toEqual({ status: 'Aberto', busca: 'nota fiscal', somenteAtrasados: true })
    expect(router.currentRoute.value.query).toEqual({
      status: 'Aberto',
      busca: 'nota fiscal',
      somenteAtrasados: 'true',
    })
  })

  it('tira a busca da URL ao enviar o campo vazio, sem tirar os outros filtros', async () => {
    responderComPaginas(1)
    const tela = await abrirTela('/tickets?busca=nota&status=Aberto')

    await buscarPor(tela, '')

    expect(ultimosFiltrosPedidos()).toEqual({ status: 'Aberto', somenteAtrasados: false })
    expect(router.currentRoute.value.fullPath).toBe('/tickets?status=Aberto')
  })

  it('mantém a busca ao mudar de página e ao mudar um filtro', async () => {
    responderComPaginas(3)
    const tela = await abrirTela('/tickets?busca=nota')

    await clicarEm(tela, 'Próxima')
    expect(router.currentRoute.value.query).toEqual({ busca: 'nota', pagina: '2' })

    await filtrarPor(tela, 'status', 'Aberto')
    expect(router.currentRoute.value.query).toEqual({ busca: 'nota', status: 'Aberto' })
    expect(ultimosFiltrosPedidos()).toEqual({ busca: 'nota', status: 'Aberto', somenteAtrasados: false })
  })

  it('abre com a busca que está na URL', async () => {
    responderComPaginas(1)

    const tela = await abrirTela('/tickets?busca=nota%20fiscal')

    expect(ultimosFiltrosPedidos()).toEqual({ busca: 'nota fiscal', somenteAtrasados: false })
    expect(textoDaBusca(tela)).toBe('nota fiscal')
  })

  it.each([
    { caso: 'vem vazia', query: 'busca=' },
    { caso: 'vem sem valor', query: 'busca' },
    { caso: 'vem repetida', query: 'busca=nota&busca=estoque' },
  ])('ignora a busca da URL quando ela $caso', async ({ query }) => {
    responderComPaginas(1)

    const tela = await abrirTela(`/tickets?${query}`)

    expect(ultimosFiltrosPedidos()).toEqual({ somenteAtrasados: false })
    expect(textoDaBusca(tela)).toBe('')
  })

  it('devolve ao campo o texto da busca anterior com o Voltar do navegador', async () => {
    responderComPaginas(1)
    const tela = await abrirTela('/tickets?busca=nota')
    await buscarPor(tela, 'estoque')
    expect(textoDaBusca(tela)).toBe('estoque')

    router.back()

    await vi.waitFor(() => expect(textoDaBusca(tela)).toBe('nota'))
    expect(ultimosFiltrosPedidos()).toEqual({ busca: 'nota', somenteAtrasados: false })
  })

  it('mostra só ao lado do campo o erro da busca longa demais, até a próxima busca', async () => {
    responderComPaginas(3)
    const tela = await abrirTela()
    vi.mocked(listarTickets).mockRejectedValueOnce({
      isAxiosError: true,
      response: { status: 400, data: { errors: { busca: ['A busca deve ter até 120 caracteres.'] } } },
    })

    await buscarPor(tela, 'a'.repeat(121))
    expect(ultimosFiltrosPedidos()?.busca).toHaveLength(121)
    expect(tela.get('form .erro').text()).toBe('A busca deve ter até 120 caracteres.')
    expect(textoDaBusca(tela)).toHaveLength(121)
    // Nem o aviso em branco, nem a lista de antes, nem a frase que diria que a busca foi feita e não achou nada.
    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(tela.find('table').exists()).toBe(false)
    expect(tela.find('nav').exists()).toBe(false)
    expect(tela.text()).not.toContain('Nenhum chamado')
    expect(tela.text()).not.toContain('Carregando')

    await buscarPor(tela, 'nota')
    expect(tela.find('form .erro').exists()).toBe(false)
    expect(numerosNaTela(tela)).toEqual(['1'])
  })
})
