import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'
import { RouterView } from 'vue-router'

import { detalharTicket, listarTickets } from '@/api/tickets'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { TicketResponse } from '@/types/api'

vi.mock('@/api/tickets')

const ticket: TicketResponse = {
  id: 7,
  titulo: 'Receita sai sem o registro',
  descricao: 'O campo do registro fica em branco.\nAcontece em toda receita impressa.',
  prioridade: 'Critica',
  modulo: 'ReceituarioAgronomico',
  status: 'Resolvido',
  solicitante: { id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738', nome: 'Bruno Lima' },
  responsavel: { id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10', nome: 'Ana Souza' },
  abertoEm: '2026-12-21T13:30:00+00:00',
  prazo: '2026-12-21T17:30:00+00:00',
  resolvidoEm: '2026-12-21T16:05:00+00:00',
  atrasado: false,
  comentarios: [
    {
      autor: { id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10', nome: 'Ana Souza' },
      texto: 'O registro está preenchido?\nConfira no cadastro do agrônomo.',
      comentadoEm: '2026-12-21T14:00:00+00:00',
    },
    {
      autor: { id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738', nome: 'Bruno Lima' },
      texto: 'Faltava preencher, obrigado.',
      comentadoEm: '2026-12-21T15:45:00+00:00',
    },
  ],
}

// Monta a tela pela rota, e não direto, para conferir também que o número do endereço chega a ela.
async function abrirTela(endereco = '/tickets/7') {
  await router.push(endereco)
  const tela = mount(RouterView, { global: { plugins: [router] } })
  await flushPromises()

  return tela
}

function lerDados(tela: VueWrapper): Record<string, string> {
  return Object.fromEntries(
    tela.findAll('dl > div').map((dado) => [dado.get('dt').text(), dado.get('dd').text()]),
  )
}

describe('tela do chamado', () => {
  // O router é o mesmo em todos os testes. Sem desmontar, a tela de um teste reagiria à troca de endereço do seguinte.
  enableAutoUnmount(afterEach)

  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
    useSessaoStore().entrar({
      token: 'token-de-teste',
      id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738',
      nome: 'Bruno Lima',
      perfil: 'Cliente',
    })
    vi.mocked(detalharTicket).mockReset()
    vi.mocked(listarTickets).mockReset()
  })

  it('avisa que está carregando só até a API responder', async () => {
    let responder = (_ticket: TicketResponse) => {}
    vi.mocked(detalharTicket).mockReturnValue(
      new Promise((resolve) => {
        responder = resolve
      }),
    )

    const tela = await abrirTela()
    expect(tela.text()).toBe('Carregando chamado...')

    responder(ticket)
    await flushPromises()
    expect(tela.text()).not.toContain('Carregando')
    expect(tela.get('h1').text()).toBe('Receita sai sem o registro')
  })

  it('mostra todos os dados do chamado que está no endereço', async () => {
    vi.mocked(detalharTicket).mockResolvedValue(ticket)

    const tela = await abrirTela('/tickets/7')

    expect(vi.mocked(detalharTicket).mock.calls).toEqual([[7]])
    expect(tela.get('h1').text()).toBe('Receita sai sem o registro')
    expect(lerDados(tela)).toEqual({
      Número: '7',
      Status: 'Resolvido',
      Prioridade: 'Crítica',
      Módulo: 'Receituário agronômico',
      Solicitante: 'Bruno Lima',
      Responsável: 'Ana Souza',
      'Aberto em': '21/12/2026, 10:30',
      Prazo: '21/12/2026, 14:30',
      'Resolvido em': '21/12/2026, 13:05',
    })
    // O textContent, ao contrário do text(), não apara o texto: um espaço a mais no template apareceria na tela.
    expect(tela.get('.descricao').element.textContent).toBe(ticket.descricao)
  })

  it('não mostra a data da resolução enquanto o chamado não foi resolvido', async () => {
    vi.mocked(detalharTicket).mockResolvedValue({ ...ticket, status: 'EmAtendimento', resolvidoEm: null })

    const tela = await abrirTela()

    expect(lerDados(tela)).not.toHaveProperty('Resolvido em')
    expect(lerDados(tela).Status).toBe('Em atendimento')
  })

  it('diz que o chamado está sem responsável quando ninguém o assumiu', async () => {
    vi.mocked(detalharTicket).mockResolvedValue({
      ...ticket,
      status: 'Aberto',
      responsavel: null,
      resolvidoEm: null,
    })

    const tela = await abrirTela()

    expect(lerDados(tela).Responsável).toBe('Sem responsável')
  })

  it('marca o chamado atrasado', async () => {
    vi.mocked(detalharTicket).mockResolvedValue({
      ...ticket,
      status: 'EmAtendimento',
      resolvidoEm: null,
      atrasado: true,
    })

    const tela = await abrirTela()

    expect(lerDados(tela).Status).toContain('Atrasado')
  })

  it('mostra o autor, a data e o texto de cada comentário, na ordem em que a API manda', async () => {
    vi.mocked(detalharTicket).mockResolvedValue(ticket)

    const tela = await abrirTela()
    const comentarios = tela.findAll('ol > li').map((comentario) => ({
      autor: comentario.get('.autor').text(),
      data: comentario.get('.data').text(),
      texto: comentario.get('.texto').element.textContent,
    }))

    expect(comentarios).toEqual([
      {
        autor: 'Ana Souza',
        data: '21/12/2026, 11:00',
        texto: 'O registro está preenchido?\nConfira no cadastro do agrônomo.',
      },
      { autor: 'Bruno Lima', data: '21/12/2026, 12:45', texto: 'Faltava preencher, obrigado.' },
    ])
    expect(tela.text()).not.toContain('Nenhum comentário')
  })

  it('avisa que não há nenhum comentário, sem esconder o chamado', async () => {
    vi.mocked(detalharTicket).mockResolvedValue({ ...ticket, comentarios: [] })

    const tela = await abrirTela()

    expect(tela.text()).toContain('Nenhum comentário ainda.')
    expect(tela.find('ol').exists()).toBe(false)
    expect(tela.get('h1').text()).toBe('Receita sai sem o registro')
  })

  it.each([
    { caso: 'com detail', corpo: { status: 404, detail: 'Chamado não encontrado.' } },
    // É a resposta a um número que não cabe num int: a rota da API não o aceita, e o erro sai sem explicação.
    { caso: 'sem detail', corpo: { status: 404, title: 'Not Found' } },
  ])('diz que o chamado não foi encontrado quando a API responde 404 $caso', async ({ corpo }) => {
    vi.mocked(detalharTicket).mockRejectedValue({ isAxiosError: true, response: { status: 404, data: corpo } })

    const tela = await abrirTela('/tickets/99999999999')

    expect(tela.get('[role="alert"]').text()).toBe('Chamado não encontrado.')
    expect(tela.text()).not.toContain('Carregando')
    expect(router.currentRoute.value.fullPath).toBe('/tickets/99999999999')
  })

  it('mostra a mensagem da API quando ela responde com outro erro', async () => {
    vi.mocked(detalharTicket).mockRejectedValue({
      isAxiosError: true,
      response: { status: 500, data: { detail: 'Ocorreu um erro inesperado.' } },
    })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe('Ocorreu um erro inesperado.')
  })

  it('mostra uma mensagem própria quando a API não responde', async () => {
    vi.mocked(detalharTicket).mockRejectedValue({ isAxiosError: true })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe(
      'Não foi possível falar com o servidor. Tente de novo em instantes.',
    )
  })

  it('troca o chamado quando só o número do endereço muda', async () => {
    vi.mocked(detalharTicket).mockImplementation(async (id) => ({ ...ticket, id }))
    const tela = await abrirTela('/tickets/7')

    await router.push('/tickets/8')
    await flushPromises()

    expect(lerDados(tela).Número).toBe('8')
  })

  it('fica com o chamado do endereço atual quando o do anterior chega depois', async () => {
    let responderAtrasada = (_ticket: TicketResponse) => {}
    vi.mocked(detalharTicket)
      .mockReturnValueOnce(
        new Promise((resolve) => {
          responderAtrasada = resolve
        }),
      )
      .mockResolvedValueOnce({ ...ticket, id: 8 })
    const tela = await abrirTela('/tickets/7')
    await router.push('/tickets/8')
    await flushPromises()

    responderAtrasada(ticket)
    await flushPromises()

    expect(lerDados(tela).Número).toBe('8')
  })

  it('volta da tela do chamado à lista com os mesmos filtros', async () => {
    vi.mocked(detalharTicket).mockResolvedValue(ticket)
    vi.mocked(listarTickets).mockResolvedValue({
      itens: [ticket],
      total: 1,
      pagina: 1,
      tamanhoPagina: 20,
      totalPaginas: 1,
    })
    const tela = await abrirTela('/tickets?status=Resolvido&busca=receita')
    await tela.get('tbody a').trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.fullPath).toBe('/tickets/7')
    expect(tela.get('h1').text()).toBe('Receita sai sem o registro')

    router.back()

    await vi.waitFor(() => expect(tela.find('table').exists()).toBe(true))
    expect(router.currentRoute.value.fullPath).toBe('/tickets?status=Resolvido&busca=receita')
    expect(vi.mocked(listarTickets).mock.lastCall).toEqual([
      1,
      { status: 'Resolvido', busca: 'receita', somenteAtrasados: false },
    ])
  })
})
