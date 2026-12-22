import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'
import { RouterView } from 'vue-router'

import {
  alterarStatusDoTicket,
  assumirTicket,
  comentarTicket,
  detalharTicket,
  listarTickets,
} from '@/api/tickets'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { ComentarioResponse, StatusTicket, TicketResponse } from '@/types/api'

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

const comentarioNovo: ComentarioResponse = {
  autor: { id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738', nome: 'Bruno Lima' },
  texto: 'O erro voltou.',
  comentadoEm: '2026-12-21T18:20:00+00:00',
}

// Monta a tela pela rota, e não direto, para conferir também que o número do endereço chega a ela. Fora do documento, o clique no
// botão Comentar não enviaria o formulário.
async function abrirTela(endereco = '/tickets/7') {
  await router.push(endereco)
  const tela = mount(RouterView, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()

  return tela
}

// O link aparece em qualquer situação. O que sobra é o que a tela diz do chamado.
function textoSemOLinkDeVolta(tela: VueWrapper): string {
  return tela.text().replace('Voltar aos chamados', '').trim()
}

function lerDados(tela: VueWrapper): Record<string, string> {
  return Object.fromEntries(
    tela.findAll('dl > div').map((dado) => [dado.get('dt').text(), dado.get('dd').text()]),
  )
}

function lerComentarios(tela: VueWrapper) {
  return tela.findAll('ol > li').map((comentario) => ({
    autor: comentario.get('.autor').text(),
    data: comentario.get('.data').text(),
    texto: comentario.get('.texto').element.textContent,
  }))
}

async function comentar(tela: VueWrapper, texto: string) {
  await tela.get('#comentario').setValue(texto)
  await tela.get('form').trigger('submit')
  await flushPromises()
}

function lerAcoes(tela: VueWrapper): string[] {
  return tela.findAll('[aria-label="Ações"] button').map((botao) => botao.text())
}

// Clica pelo próprio elemento, porque o trigger do Vue Test Utils ignora o botão desabilitado por conta dele.
async function clicarEm(tela: VueWrapper, acao: string) {
  const botao = tela.findAll<HTMLButtonElement>('[aria-label="Ações"] button').find((item) => item.text() === acao)
  botao!.element.click()
  await flushPromises()
}

// Imita o erro que as funções de api/ deixam passar. O Axios marca os seus com isAxiosError.
function erroDaApi(status: number, detail: string) {
  return { isAxiosError: true, response: { status, data: { detail } } }
}

// Imita o que a releitura da sessão faz quando alguém entra em outra aba: a pessoa muda sem a tela ser montada de novo.
function entrarComoAna() {
  useSessaoStore().entrar({
    token: 'token-da-ana',
    id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
    nome: 'Ana Souza',
    perfil: 'Agente',
  })
}

// A mesma pessoa de entrarComoAna, com o mesmo Id, depois de perder o perfil de atendente.
function entrarComoAnaCliente() {
  useSessaoStore().entrar({
    token: 'token-novo-da-ana',
    id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
    nome: 'Ana Souza',
    perfil: 'Cliente',
  })
}

function entrarComoDiego() {
  useSessaoStore().entrar({
    token: 'token-do-diego',
    id: '5e1c9a37-84bd-4f20-a6c3-2b7d0f9e4a61',
    nome: 'Diego Ramos',
    perfil: 'Cliente',
  })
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
    vi.mocked(alterarStatusDoTicket).mockReset()
    vi.mocked(assumirTicket).mockReset()
    vi.mocked(comentarTicket).mockReset()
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
    expect(textoSemOLinkDeVolta(tela)).toBe('Carregando chamado...')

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

    expect(lerComentarios(tela)).toEqual([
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

  it('põe o comentário novo no fim da lista, sem buscar o chamado de novo', async () => {
    // A tela acrescenta o comentário à lista que recebeu. Sem a cópia, ele ficaria também no chamado dos outros testes.
    vi.mocked(detalharTicket).mockResolvedValue({ ...ticket, comentarios: [...ticket.comentarios] })
    vi.mocked(comentarTicket).mockResolvedValue(comentarioNovo)
    const tela = await abrirTela('/tickets/7')

    await comentar(tela, '  O erro voltou.  ')

    expect(vi.mocked(comentarTicket).mock.calls).toEqual([[7, { texto: '  O erro voltou.  ' }]])
    expect(lerComentarios(tela).map((comentario) => comentario.autor)).toEqual([
      'Ana Souza',
      'Bruno Lima',
      'Bruno Lima',
    ])
    expect(lerComentarios(tela)[2]).toEqual({
      autor: 'Bruno Lima',
      data: '21/12/2026, 15:20',
      texto: 'O erro voltou.',
    })
    expect(tela.get<HTMLTextAreaElement>('#comentario').element.value).toBe('')
    expect(detalharTicket).toHaveBeenCalledTimes(1)
  })

  it('troca o aviso de que não há comentários pelo primeiro', async () => {
    vi.mocked(detalharTicket).mockResolvedValue({ ...ticket, comentarios: [] })
    vi.mocked(comentarTicket).mockResolvedValue(comentarioNovo)
    const tela = await abrirTela()

    await comentar(tela, 'O erro voltou.')

    expect(lerComentarios(tela)).toHaveLength(1)
    expect(tela.text()).not.toContain('Nenhum comentário')
  })

  it('não põe o comentário em outro chamado quando a resposta chega depois da troca de endereço', async () => {
    let responderAtrasada = (_comentario: ComentarioResponse) => {}
    vi.mocked(comentarTicket).mockReturnValue(
      new Promise((resolve) => {
        responderAtrasada = resolve
      }),
    )
    vi.mocked(detalharTicket).mockImplementation(async (id) => ({ ...ticket, id, comentarios: [] }))
    const tela = await abrirTela('/tickets/7')
    await comentar(tela, 'O erro voltou.')
    await router.push('/tickets/8')
    await flushPromises()

    responderAtrasada(comentarioNovo)
    await flushPromises()

    expect(lerDados(tela).Número).toBe('8')
    expect(lerComentarios(tela)).toEqual([])
  })

  it.each<StatusTicket>(['Aberto', 'EmAtendimento', 'AguardandoCliente', 'Resolvido'])(
    'deixa comentar no chamado com status %s',
    async (status) => {
      vi.mocked(detalharTicket).mockResolvedValue({ ...ticket, status })

      const tela = await abrirTela()

      expect(tela.find('#comentario').exists()).toBe(true)
    },
  )

  it('não mostra o formulário no chamado fechado, mas mostra os comentários que ele já tem', async () => {
    vi.mocked(detalharTicket).mockResolvedValue({ ...ticket, status: 'Fechado' })

    const tela = await abrirTela()

    expect(tela.find('form').exists()).toBe(false)
    expect(lerComentarios(tela)).toHaveLength(2)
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

  it('volta pelo link à lista com os filtros e a página de antes', async () => {
    vi.mocked(detalharTicket).mockResolvedValue(ticket)
    vi.mocked(listarTickets).mockResolvedValue({
      itens: [ticket],
      total: 21,
      pagina: 2,
      tamanhoPagina: 20,
      totalPaginas: 2,
    })
    const tela = await abrirTela('/tickets?status=Resolvido&busca=receita&pagina=2')
    await tela.get('tbody a').trigger('click')
    await flushPromises()

    await tela.get('.voltar').trigger('click')
    await flushPromises()

    expect(router.currentRoute.value.fullPath).toBe('/tickets?status=Resolvido&busca=receita&pagina=2')
    expect(vi.mocked(listarTickets).mock.lastCall).toEqual([
      2,
      { status: 'Resolvido', busca: 'receita', somenteAtrasados: false },
    ])
  })

  it.each(['/tickets/novo', '/painel', '/login', '/tickets/8'])(
    'volta pelo link à lista sem filtros quando a pessoa veio de %s',
    async (origem) => {
      entrarComoAna()
      vi.mocked(detalharTicket).mockResolvedValue(ticket)
      await router.push('/tickets?status=Resolvido')
      await router.push(origem)
      expect(router.currentRoute.value.path).toBe(origem)

      const tela = await abrirTela()

      expect(tela.get('.voltar').text()).toBe('Voltar aos chamados')
      expect(tela.get('.voltar').attributes('href')).toBe('/tickets')
    },
  )

  it('não leva ao outro chamado os filtros da lista de onde veio o primeiro', async () => {
    vi.mocked(detalharTicket).mockResolvedValue(ticket)
    await router.push('/tickets?status=Resolvido')
    const tela = await abrirTela()
    expect(tela.get('.voltar').attributes('href')).toBe('/tickets?status=Resolvido')

    await router.push('/tickets/8')
    await flushPromises()

    expect(tela.get('.voltar').attributes('href')).toBe('/tickets')
  })

  it('oferece a volta à lista também quando o chamado não é encontrado', async () => {
    vi.mocked(detalharTicket).mockRejectedValue(erroDaApi(404, 'Chamado não encontrado.'))

    const tela = await abrirTela()

    expect(tela.find('h1').exists()).toBe(false)
    expect(tela.get('.voltar').text()).toBe('Voltar aos chamados')
  })

  it('busca o chamado de novo quando outra pessoa entra, com as ações dela e sem o comentário começado', async () => {
    vi.mocked(detalharTicket).mockResolvedValueOnce(ticket)
    const tela = await abrirTela('/tickets/7')
    expect(lerAcoes(tela)).toEqual([])
    await tela.get('#comentario').setValue('O erro voltou.')
    let responder = (_ticket: TicketResponse) => {}
    vi.mocked(detalharTicket).mockReturnValueOnce(
      new Promise((resolve) => {
        responder = resolve
      }),
    )

    entrarComoAna()
    await flushPromises()

    expect(vi.mocked(detalharTicket).mock.calls).toEqual([[7], [7]])
    expect(textoSemOLinkDeVolta(tela)).toBe('Carregando chamado...')

    responder({ ...ticket, titulo: 'Receita sai sem o número' })
    await flushPromises()

    expect(tela.get('h1').text()).toBe('Receita sai sem o número')
    expect(lerAcoes(tela)).toEqual(['Reabrir', 'Fechar'])
    expect(tela.get<HTMLTextAreaElement>('#comentario').element.value).toBe('')
  })

  it('tira o chamado da tela quando entra um cliente que não pode vê-lo', async () => {
    vi.mocked(detalharTicket)
      .mockResolvedValueOnce(ticket)
      .mockRejectedValueOnce(erroDaApi(404, 'Chamado não encontrado.'))
    const tela = await abrirTela()

    entrarComoDiego()
    await flushPromises()

    // O texto inteiro, para garantir que não sobrou nada do chamado da pessoa anterior.
    expect(textoSemOLinkDeVolta(tela)).toBe('Chamado não encontrado.')
  })

  it('tira o chamado da tela quando a própria pessoa entra de novo como cliente e não pode mais vê-lo', async () => {
    entrarComoAna()
    vi.mocked(detalharTicket)
      .mockResolvedValueOnce(ticket)
      .mockRejectedValueOnce(erroDaApi(404, 'Chamado não encontrado.'))
    const tela = await abrirTela()

    entrarComoAnaCliente()
    await flushPromises()

    expect(textoSemOLinkDeVolta(tela)).toBe('Chamado não encontrado.')
  })

  it('ignora o chamado pedido pela pessoa anterior quando ele chega depois da troca', async () => {
    let responderAtrasada = (_ticket: TicketResponse) => {}
    vi.mocked(detalharTicket)
      .mockReturnValueOnce(
        new Promise((resolve) => {
          responderAtrasada = resolve
        }),
      )
      .mockRejectedValueOnce(erroDaApi(404, 'Chamado não encontrado.'))
    const tela = await abrirTela()
    entrarComoDiego()
    await flushPromises()

    responderAtrasada(ticket)
    await flushPromises()

    expect(textoSemOLinkDeVolta(tela)).toBe('Chamado não encontrado.')
  })

  it('não busca o chamado de novo quando a pessoa sai', async () => {
    vi.mocked(detalharTicket).mockResolvedValue(ticket)
    await abrirTela()

    useSessaoStore().sair()
    await flushPromises()

    expect(detalharTicket).toHaveBeenCalledTimes(1)
  })

  describe('ações do atendente', () => {
    const emAberto: TicketResponse = { ...ticket, status: 'Aberto', responsavel: null, resolvidoEm: null }
    const comAna: TicketResponse = { ...ticket, status: 'EmAtendimento', resolvidoEm: null }
    const comCarla: TicketResponse = {
      ...comAna,
      responsavel: { id: 'c3b7e9d4-52a8-4f61-8e0b-6d9f1a7c2e35', nome: 'Carla Mendes' },
    }

    beforeEach(() => {
      entrarComoAna()
    })

    // O jsdom não calcula layout, mas a ordem do HTML é a da tela estreita, do teclado e do leitor de tela.
    it('põe o status e as ações antes da descrição, dos comentários e do campo de comentar', async () => {
      vi.mocked(detalharTicket).mockResolvedValue(comAna)
      const tela = await abrirTela('/tickets/7')

      const partes = tela.findAll('.selo, [aria-label="Ações"], .descricao, ol, #comentario')

      expect(partes.map((parte) => parte.element)).toEqual([
        tela.get('.selo').element,
        tela.get('[aria-label="Ações"]').element,
        tela.get('.descricao').element,
        tela.get('ol').element,
        tela.get('#comentario').element,
      ])
    })

    it.each([
      { acao: 'Assumir', atual: emAberto },
      { acao: 'Assumir para mim', atual: comCarla },
    ])('assume o chamado com $acao',async ({ acao, atual }) => {
      vi.mocked(detalharTicket).mockResolvedValue(atual)
      vi.mocked(assumirTicket).mockResolvedValue()
      const tela = await abrirTela('/tickets/7')

      await clicarEm(tela, acao)

      expect(vi.mocked(assumirTicket).mock.calls).toEqual([[7]])
      expect(alterarStatusDoTicket).not.toHaveBeenCalled()
    })

    it.each<{ acao: string; atual: StatusTicket; pedido: StatusTicket }>([
      { acao: 'Aguardar cliente', atual: 'EmAtendimento', pedido: 'AguardandoCliente' },
      { acao: 'Resolver', atual: 'EmAtendimento', pedido: 'Resolvido' },
      { acao: 'Retomar atendimento', atual: 'AguardandoCliente', pedido: 'EmAtendimento' },
      { acao: 'Resolver', atual: 'AguardandoCliente', pedido: 'Resolvido' },
      { acao: 'Reabrir', atual: 'Resolvido', pedido: 'EmAtendimento' },
    ])('pede o status $pedido com $acao no chamado $atual', async ({ acao, atual, pedido }) => {
      vi.mocked(detalharTicket).mockResolvedValue({ ...ticket, status: atual })
      vi.mocked(alterarStatusDoTicket).mockResolvedValue()
      const tela = await abrirTela('/tickets/7')

      await clicarEm(tela, acao)

      expect(vi.mocked(alterarStatusDoTicket).mock.calls).toEqual([[7, { status: pedido }]])
      expect(assumirTicket).not.toHaveBeenCalled()
    })

    it.each<StatusTicket>(['Aberto', 'Resolvido'])(
      'só fecha o chamado %s depois da confirmação, e uma vez só',
      async (atual) => {
        vi.mocked(detalharTicket)
          .mockResolvedValueOnce({ ...ticket, status: atual })
          .mockResolvedValueOnce({ ...ticket, status: 'Fechado' })
        vi.mocked(alterarStatusDoTicket).mockResolvedValue()
        const tela = await abrirTela('/tickets/7')

        await clicarEm(tela, 'Fechar')
        expect(tela.get('dialog').text()).toContain('não poderá ser reaberto')
        expect(alterarStatusDoTicket).not.toHaveBeenCalled()

        await clicarEm(tela, 'Fechar chamado')
        expect(vi.mocked(alterarStatusDoTicket).mock.calls).toEqual([[7, { status: 'Fechado' }]])
        expect(tela.find('dialog').exists()).toBe(false)
        expect(lerDados(tela).Status).toBe('Fechado')
      },
    )

    it.each([
      { saida: 'Cancelar', desistir: (tela: VueWrapper) => clicarEm(tela, 'Cancelar') },
      {
        // Com o Esc, o próprio navegador fecha a janela, sem passar por nenhum botão.
        saida: 'Esc',
        desistir: async (tela: VueWrapper) => {
          tela.get<HTMLDialogElement>('dialog').element.close()
          await flushPromises()
        },
      },
    ])('não fecha o chamado quando a pessoa desiste com $saida, e deixa tentar de novo', async ({ desistir }) => {
      vi.mocked(detalharTicket).mockResolvedValue(ticket)
      const tela = await abrirTela('/tickets/7')
      await clicarEm(tela, 'Fechar')

      await desistir(tela)

      expect(tela.find('dialog').exists()).toBe(false)
      expect(alterarStatusDoTicket).not.toHaveBeenCalled()

      await clicarEm(tela, 'Fechar')
      expect(tela.get<HTMLDialogElement>('dialog').element.open).toBe(true)
    })

    it('não leva a confirmação de um chamado a outro', async () => {
      vi.mocked(detalharTicket).mockImplementation(async (id) => ({ ...ticket, id }))
      const tela = await abrirTela('/tickets/7')
      await clicarEm(tela, 'Fechar')

      await router.push('/tickets/8')
      await flushPromises()

      expect(lerDados(tela).Número).toBe('8')
      expect(tela.find('dialog').exists()).toBe(false)
      expect(alterarStatusDoTicket).not.toHaveBeenCalled()
    })

    it('mostra o status, o responsável e as ações novos depois do sucesso', async () => {
      vi.mocked(detalharTicket).mockResolvedValueOnce(emAberto).mockResolvedValueOnce(comAna)
      vi.mocked(assumirTicket).mockResolvedValue()
      const tela = await abrirTela()
      expect(lerDados(tela).Responsável).toBe('Sem responsável')

      await clicarEm(tela, 'Assumir')

      expect(lerDados(tela).Status).toBe('Em atendimento')
      expect(lerDados(tela).Responsável).toBe('Ana Souza')
      expect(lerAcoes(tela)).toEqual(['Aguardar cliente', 'Resolver'])
      expect(tela.find('[role="alert"]').exists()).toBe(false)
    })

    it('leva o foco ao status novo quando o botão da ação some', async () => {
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce({ ...ticket, status: 'Aberto', responsavel: null })
        .mockResolvedValueOnce({ ...ticket, status: 'EmAtendimento' })
      vi.mocked(assumirTicket).mockResolvedValue()
      const tela = await abrirTela()

      tela.get<HTMLButtonElement>('[aria-label="Ações"] .principal').element.focus()
      await clicarEm(tela, 'Assumir')

      const grupo = document.activeElement
      expect(grupo?.getAttribute('role')).toBe('group')
      const nome = grupo!.getAttribute('aria-labelledby')!.split(' ')
      expect(nome.map((id) => document.getElementById(id)?.textContent?.trim())).toEqual(['Status', 'Em atendimento'])
    })

    it('não tira o foco de quem já está em outro campo quando a ação termina', async () => {
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce({ ...ticket, status: 'Aberto', responsavel: null })
        .mockResolvedValueOnce({ ...ticket, status: 'EmAtendimento' })
      vi.mocked(assumirTicket).mockResolvedValue()
      const tela = await abrirTela()

      const campo = tela.get<HTMLTextAreaElement>('#comentario').element
      campo.focus()
      await clicarEm(tela, 'Assumir')

      expect(document.activeElement).toBe(campo)
    })

    it('mantém o chamado na tela e o comentário começado enquanto busca de novo', async () => {
      let responderBusca = (_ticket: TicketResponse) => {}
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce(emAberto)
        .mockReturnValueOnce(
          new Promise((resolve) => {
            responderBusca = resolve
          }),
        )
      vi.mocked(assumirTicket).mockResolvedValue()
      const tela = await abrirTela()
      await tela.get('#comentario').setValue('Vou olhar agora.')

      await clicarEm(tela, 'Assumir')

      expect(detalharTicket).toHaveBeenCalledTimes(2)
      expect(tela.text()).not.toContain('Carregando')
      expect(tela.get('h1').text()).toBe('Receita sai sem o registro')

      responderBusca(comAna)
      await flushPromises()

      expect(lerDados(tela).Status).toBe('Em atendimento')
      expect(tela.get<HTMLTextAreaElement>('#comentario').element.value).toBe('Vou olhar agora.')
    })

    it.each([
      {
        caso: 'o resolveu',
        novo: ticket,
        recusa: 'Um chamado resolvido só pode ser fechado ou reaberto.',
        acoes: ['Reabrir', 'Fechar'],
      },
      // Sem nenhuma ação para mostrar, a mensagem precisa continuar na tela.
      {
        caso: 'o fechou',
        novo: { ...ticket, status: 'Fechado' as const },
        recusa: 'Um chamado fechado não pode mais mudar de status.',
        acoes: [],
      },
    ])('mostra a recusa da API e atualiza as ações quando outra pessoa $caso antes', async ({ novo, recusa, acoes }) => {
      vi.mocked(detalharTicket).mockResolvedValueOnce(comAna).mockResolvedValueOnce(novo)
      vi.mocked(alterarStatusDoTicket).mockRejectedValue(erroDaApi(422, recusa))
      const tela = await abrirTela()

      await clicarEm(tela, 'Aguardar cliente')

      expect(tela.get('[role="alert"]').text()).toBe(recusa)
      expect(lerAcoes(tela)).toEqual(acoes)
      expect(tela.get('h1').text()).toBe('Receita sai sem o registro')
    })

    it.each([
      {
        caso: 'assumir',
        funcao: assumirTicket,
        acao: 'Assumir',
        atual: emAberto,
        novo: comCarla,
        acoes: ['Assumir para mim', 'Aguardar cliente', 'Resolver'],
      },
      {
        caso: 'mudar o status',
        funcao: alterarStatusDoTicket,
        acao: 'Aguardar cliente',
        atual: comAna,
        novo: ticket,
        acoes: ['Reabrir', 'Fechar'],
      },
    ])(
      'mostra o conflito, atualiza as ações e mantém o comentário começado ao $caso junto com outra pessoa',
      async ({ funcao, acao, atual, novo, acoes }) => {
        const conflito =
          'Outra pessoa alterou o chamado ao mesmo tempo. Confira como ele está agora e tente novamente.'
        vi.mocked(detalharTicket).mockResolvedValueOnce(atual).mockResolvedValueOnce(novo)
        vi.mocked(funcao).mockRejectedValue(erroDaApi(409, conflito))
        const tela = await abrirTela()
        await tela.get('#comentario').setValue('Vou olhar agora.')

        await clicarEm(tela, acao)

        expect(tela.get('[role="alert"]').text()).toBe(conflito)
        expect(detalharTicket).toHaveBeenCalledTimes(2)
        expect(lerAcoes(tela)).toEqual(acoes)
        expect(tela.get<HTMLTextAreaElement>('#comentario').element.value).toBe('Vou olhar agora.')
        // A ação não se repete sozinha: quem decide é a pessoa, depois de ver como o chamado ficou.
        expect(funcao).toHaveBeenCalledTimes(1)
      },
    )

    it.each([
      {
        caso: 'da API',
        erro: erroDaApi(500, 'Ocorreu um erro inesperado.'),
        esperada: 'Ocorreu um erro inesperado.',
      },
      {
        caso: 'própria, quando ela não responde',
        erro: { isAxiosError: true },
        esperada: 'Não foi possível falar com o servidor. Tente de novo em instantes.',
      },
    ])('mostra a mensagem $caso, sem buscar de novo, e a apaga na tentativa seguinte', async ({ erro, esperada }) => {
      vi.mocked(detalharTicket).mockResolvedValueOnce(comAna).mockResolvedValueOnce(ticket)
      vi.mocked(alterarStatusDoTicket).mockRejectedValueOnce(erro).mockResolvedValueOnce()
      const tela = await abrirTela()

      await clicarEm(tela, 'Resolver')

      expect(tela.get('[role="alert"]').text()).toBe(esperada)
      expect(lerDados(tela).Status).toBe('Em atendimento')
      expect(detalharTicket).toHaveBeenCalledTimes(1)

      await clicarEm(tela, 'Resolver')

      expect(tela.find('[role="alert"]').exists()).toBe(false)
      expect(lerDados(tela).Status).toBe('Resolvido')
    })

    it('diz que a mudança foi feita quando só a nova busca falha', async () => {
      vi.mocked(detalharTicket).mockResolvedValueOnce(comAna).mockRejectedValueOnce({ isAxiosError: true })
      vi.mocked(alterarStatusDoTicket).mockResolvedValue()
      const tela = await abrirTela()

      await clicarEm(tela, 'Resolver')

      expect(tela.get('[role="alert"]').text()).toBe(
        'A mudança foi feita, mas não foi possível atualizar a tela. Recarregue a página.',
      )
      expect(tela.get('h1').text()).toBe('Receita sai sem o registro')
    })

    it('mantém a recusa da API na tela quando a nova busca também falha', async () => {
      const recusa = 'Um chamado resolvido só pode ser fechado ou reaberto.'
      vi.mocked(detalharTicket).mockResolvedValueOnce(comAna).mockRejectedValueOnce({ isAxiosError: true })
      vi.mocked(alterarStatusDoTicket).mockRejectedValue(erroDaApi(422, recusa))
      const tela = await abrirTela()

      await clicarEm(tela, 'Aguardar cliente')

      expect(tela.get('[role="alert"]').text()).toBe(recusa)
    })

    it('não repete a ação com um segundo clique antes de a tela mostrar o resultado', async () => {
      let responderAcao = () => {}
      let responderBusca = (_ticket: TicketResponse) => {}
      vi.mocked(assumirTicket).mockReturnValue(
        new Promise((resolve) => {
          responderAcao = resolve
        }),
      )
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce(emAberto)
        .mockReturnValueOnce(
          new Promise((resolve) => {
            responderBusca = resolve
          }),
        )
      const tela = await abrirTela()

      await clicarEm(tela, 'Assumir')
      await clicarEm(tela, 'Assumir')
      await clicarEm(tela, 'Fechar')
      responderAcao()
      await flushPromises()
      // A API já respondeu, mas os botões ainda são os do status antigo.
      await clicarEm(tela, 'Assumir')

      expect(assumirTicket).toHaveBeenCalledTimes(1)
      expect(alterarStatusDoTicket).not.toHaveBeenCalled()

      responderBusca(comAna)
      await flushPromises()

      expect(tela.findAll('[aria-label="Ações"] button:disabled')).toHaveLength(0)
    })

    it.each([
      { caso: 'o sucesso', responder: (terminar: () => void) => terminar() },
      {
        caso: 'a recusa',
        responder: (_terminar: () => void, recusar: (erro: unknown) => void) =>
          recusar(erroDaApi(422, 'Um chamado resolvido só pode ser fechado ou reaberto.')),
      },
    ])('não leva $caso de uma ação a outro chamado quando a resposta chega depois da troca', async ({ responder }) => {
      let terminar = () => {}
      let recusar = (_erro: unknown) => {}
      vi.mocked(alterarStatusDoTicket).mockReturnValue(
        new Promise((resolve, reject) => {
          terminar = resolve
          recusar = reject
        }),
      )
      vi.mocked(detalharTicket).mockImplementation(async (id) => ({ ...comAna, id }))
      const tela = await abrirTela('/tickets/7')
      await clicarEm(tela, 'Resolver')
      await router.push('/tickets/8')
      await flushPromises()
      expect(tela.findAll('[aria-label="Ações"] button:disabled')).toHaveLength(0)

      responder(terminar, recusar)
      await flushPromises()

      expect(lerDados(tela).Número).toBe('8')
      expect(tela.find('[role="alert"]').exists()).toBe(false)
    })

    it.each([
      { caso: 'o sucesso', responder: (terminar: () => void) => terminar() },
      {
        caso: 'a recusa',
        responder: (_terminar: () => void, recusar: (erro: unknown) => void) =>
          recusar(erroDaApi(422, 'Um chamado resolvido só pode ser fechado ou reaberto.')),
      },
    ])('ignora $caso da ação da pessoa anterior quando a resposta chega depois da troca', async ({ responder }) => {
      let terminar = () => {}
      let recusar = (_erro: unknown) => {}
      vi.mocked(alterarStatusDoTicket).mockReturnValue(
        new Promise((resolve, reject) => {
          terminar = resolve
          recusar = reject
        }),
      )
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce(comAna)
        .mockRejectedValueOnce(erroDaApi(404, 'Chamado não encontrado.'))
      const tela = await abrirTela()
      await clicarEm(tela, 'Resolver')
      entrarComoDiego()
      await flushPromises()

      responder(terminar, recusar)
      await flushPromises()

      expect(textoSemOLinkDeVolta(tela)).toBe('Chamado não encontrado.')
      // Uma busca de cada pessoa. A que viria depois da ação iria com o token de quem não a fez.
      expect(detalharTicket).toHaveBeenCalledTimes(2)
    })

    it('ignora a ação pedida com o perfil anterior quando a resposta chega depois da troca', async () => {
      let terminar = () => {}
      vi.mocked(alterarStatusDoTicket).mockReturnValue(
        new Promise((resolve) => {
          terminar = resolve
        }),
      )
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce(comAna)
        .mockRejectedValueOnce(erroDaApi(404, 'Chamado não encontrado.'))
      const tela = await abrirTela()
      await clicarEm(tela, 'Resolver')
      entrarComoAnaCliente()
      await flushPromises()

      terminar()
      await flushPromises()

      expect(textoSemOLinkDeVolta(tela)).toBe('Chamado não encontrado.')
      // Uma busca de cada perfil. A que viria depois da ação não é mais necessária.
      expect(detalharTicket).toHaveBeenCalledTimes(2)
    })

    it('ignora a nova busca da ação quando a pessoa muda durante ela', async () => {
      let responderBusca = (_ticket: TicketResponse) => {}
      const comoCarlaVe = { ...comAna, titulo: 'Receita sai sem o número' }
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce(comAna)
        .mockReturnValueOnce(
          new Promise((resolve) => {
            responderBusca = resolve
          }),
        )
        .mockResolvedValueOnce(comoCarlaVe)
      vi.mocked(alterarStatusDoTicket).mockResolvedValue()
      const tela = await abrirTela()
      await clicarEm(tela, 'Resolver')
      useSessaoStore().entrar({
        token: 'token-da-carla',
        id: 'c3b7e9d4-52a8-4f61-8e0b-6d9f1a7c2e35',
        nome: 'Carla Mendes',
        perfil: 'Admin',
      })
      await flushPromises()

      responderBusca(ticket)
      await flushPromises()

      expect(tela.get('h1').text()).toBe('Receita sai sem o número')
      expect(lerAcoes(tela)).toEqual(['Assumir para mim', 'Aguardar cliente', 'Resolver'])
      expect(tela.findAll('[aria-label="Ações"] button:disabled')).toHaveLength(0)
    })

    it('não busca o chamado de novo quando a pessoa sai com uma ação em andamento', async () => {
      let terminar = () => {}
      vi.mocked(alterarStatusDoTicket).mockReturnValue(
        new Promise((resolve) => {
          terminar = resolve
        }),
      )
      vi.mocked(detalharTicket).mockResolvedValue(comAna)
      const tela = await abrirTela()
      await clicarEm(tela, 'Resolver')

      useSessaoStore().sair()
      terminar()
      await flushPromises()

      expect(detalharTicket).toHaveBeenCalledTimes(1)
    })

    // Nos três testes, a lista de comentários é copiada porque a tela acrescenta a ela o comentário novo.
    it('não muda o status enquanto um comentário espera a API', async () => {
      let responderComentario = (_comentario: ComentarioResponse) => {}
      vi.mocked(comentarTicket).mockReturnValue(
        new Promise((resolve) => {
          responderComentario = resolve
        }),
      )
      vi.mocked(detalharTicket).mockResolvedValue({ ...comAna, comentarios: [...ticket.comentarios] })
      vi.mocked(alterarStatusDoTicket).mockResolvedValue()
      const tela = await abrirTela()

      await comentar(tela, 'O erro voltou.')
      await clicarEm(tela, 'Resolver')

      expect(alterarStatusDoTicket).not.toHaveBeenCalled()
      expect(tela.findAll('[aria-label="Ações"] button:disabled')).toHaveLength(2)

      responderComentario(comentarioNovo)
      await flushPromises()

      expect(tela.findAll('[aria-label="Ações"] button:disabled')).toHaveLength(0)
      expect(lerComentarios(tela)).toHaveLength(3)
    })

    it('não comenta enquanto uma ação espera a API, nem durante a nova busca do chamado', async () => {
      let responderBusca = (_ticket: TicketResponse) => {}
      vi.mocked(detalharTicket)
        .mockResolvedValueOnce({ ...comAna, comentarios: [...ticket.comentarios] })
        .mockReturnValueOnce(
          new Promise((resolve) => {
            responderBusca = resolve
          }),
        )
      vi.mocked(alterarStatusDoTicket).mockResolvedValue()
      vi.mocked(comentarTicket).mockResolvedValue(comentarioNovo)
      const tela = await abrirTela()
      const botaoComentar = tela.get<HTMLButtonElement>('form button[type="submit"]').element

      await clicarEm(tela, 'Resolver')
      await tela.get('#comentario').setValue('O erro voltou.')
      botaoComentar.click()
      await flushPromises()

      expect(comentarTicket).not.toHaveBeenCalled()
      expect(botaoComentar.disabled).toBe(true)

      responderBusca({ ...ticket, comentarios: [...ticket.comentarios] })
      await flushPromises()
      botaoComentar.click()
      await flushPromises()

      expect(comentarTicket).toHaveBeenCalledTimes(1)
      expect(lerComentarios(tela)).toHaveLength(3)
    })

    it('libera as ações do outro chamado quando o comentário do anterior ainda espera a API', async () => {
      vi.mocked(comentarTicket).mockReturnValue(new Promise(() => {}))
      vi.mocked(detalharTicket).mockImplementation(async (id) => ({ ...comAna, id, comentarios: [] }))
      const tela = await abrirTela('/tickets/7')
      await comentar(tela, 'O erro voltou.')

      await router.push('/tickets/8')
      await flushPromises()

      expect(lerDados(tela).Número).toBe('8')
      expect(lerAcoes(tela)).toEqual(['Aguardar cliente', 'Resolver'])
      expect(tela.findAll('[aria-label="Ações"] button:disabled')).toHaveLength(0)
    })

    it('não leva a mensagem de um chamado a outro', async () => {
      vi.mocked(detalharTicket).mockImplementation(async (id) => ({ ...comAna, id }))
      vi.mocked(alterarStatusDoTicket).mockRejectedValue({ isAxiosError: true })
      const tela = await abrirTela('/tickets/7')
      await clicarEm(tela, 'Resolver')
      expect(tela.find('[role="alert"]').exists()).toBe(true)

      await router.push('/tickets/8')
      await flushPromises()

      expect(tela.find('[role="alert"]').exists()).toBe(false)
    })
  })
})
