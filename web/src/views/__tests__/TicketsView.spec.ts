import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { flushPromises, mount } from '@vue/test-utils'
import type { DOMWrapper } from '@vue/test-utils'

import { listarTickets } from '@/api/tickets'
import { useSessaoStore } from '@/stores/sessao'
import TicketsView from '@/views/TicketsView.vue'
import type { ListaDeTicketsResponse, Perfil, TicketResumoResponse } from '@/types/api'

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

async function abrirTela() {
  const tela = mount(TicketsView)
  await flushPromises()

  return tela
}

// Lê cada célula junto com o nome que aparece ao lado dela em tela estreita, onde o cabeçalho da tabela some.
function lerLinha(linha: DOMWrapper<Element>): Record<string, string> {
  return Object.fromEntries(
    linha.findAll('td').map((celula) => [celula.attributes('data-nome') ?? '', celula.text()]),
  )
}

describe('tela de chamados', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    entrarComo('Cliente')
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
})
