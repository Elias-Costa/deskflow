import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'
import { RouterView } from 'vue-router'

import { abrirTicket, detalharTicket } from '@/api/tickets'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { ProblemDetails, TicketResponse } from '@/types/api'

vi.mock('@/api/tickets')

const ticketAberto: TicketResponse = {
  id: 15,
  titulo: 'Nota fiscal não é emitida',
  descricao: 'A venda de sementes não gera a nota.\nComeçou hoje cedo.',
  prioridade: 'Critica',
  modulo: 'ReceituarioAgronomico',
  status: 'Aberto',
  solicitante: { id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738', nome: 'Bruno Lima' },
  responsavel: null,
  abertoEm: '2026-12-21T13:30:00+00:00',
  prazo: '2026-12-21T17:30:00+00:00',
  resolvidoEm: null,
  atrasado: false,
  comentarios: [],
}

// Imita o erro que as funções de api/ deixam passar. O Axios marca os seus com isAxiosError.
function erroDaApi(status: number, problema: ProblemDetails) {
  return { isAxiosError: true, response: { status, data: problema } }
}

// Monta a tela pela rota, para conferir também que o endereço leva a ela. Fora do documento, o clique no botão não enviaria o
// formulário.
async function abrirTela() {
  await router.push('/tickets/novo')
  const tela = mount(RouterView, { global: { plugins: [router] }, attachTo: document.body })
  await flushPromises()

  return tela
}

async function preencher(tela: VueWrapper) {
  await tela.get('#titulo').setValue('Nota fiscal não é emitida')
  await tela.get('#descricao').setValue('A venda de sementes não gera a nota.\nComeçou hoje cedo.')
  await tela.get('#modulo').setValue('ReceituarioAgronomico')
  await tela.get('#prioridade').setValue('Critica')
}

// Clica pelo próprio elemento, porque o trigger do Vue Test Utils ignora o botão desabilitado por conta dele.
async function clicarEmEnviar(tela: VueWrapper) {
  tela.get<HTMLButtonElement>('button[type="submit"]').element.click()
  await flushPromises()
}

function lerCampos(tela: VueWrapper) {
  return {
    titulo: tela.get<HTMLInputElement>('#titulo').element.value,
    descricao: tela.get<HTMLTextAreaElement>('#descricao').element.value,
    modulo: tela.get<HTMLSelectElement>('#modulo').element.value,
    prioridade: tela.get<HTMLSelectElement>('#prioridade').element.value,
  }
}

function errosAoLadoDe(tela: VueWrapper, campo: string): string[] {
  return tela.findAll(`#${campo} ~ .erro`).map((erro) => erro.text())
}

function textosDasOpcoes(tela: VueWrapper, campo: 'modulo' | 'prioridade'): string[] {
  return tela.findAll(`#${campo} option`).map((opcao) => opcao.text())
}

describe('tela de abrir chamado', () => {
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
    vi.mocked(abrirTicket).mockReset()
    vi.mocked(detalharTicket).mockReset()
  })

  it('dá um rótulo a cada campo e mostra as opções em português', async () => {
    const tela = await abrirTela()

    expect(tela.findAll('label').map((rotulo) => [rotulo.text(), rotulo.attributes('for')])).toEqual([
      ['Título', 'titulo'],
      ['Descrição', 'descricao'],
      ['Módulo', 'modulo'],
      ['Prioridade', 'prioridade'],
    ])
    expect(textosDasOpcoes(tela, 'modulo')).toEqual([
      'Selecione',
      'Vendas',
      'Estoque',
      'Fiscal',
      'Financeiro',
      'Receituário agronômico',
      'Outro',
    ])
    expect(textosDasOpcoes(tela, 'prioridade')).toEqual(['Selecione', 'Baixa', 'Média', 'Alta', 'Crítica'])
  })

  it('leva ao detalhe do chamado com o número que a API devolveu', async () => {
    vi.mocked(abrirTicket).mockResolvedValue(ticketAberto)
    vi.mocked(detalharTicket).mockResolvedValue(ticketAberto)
    const tela = await abrirTela()

    await preencher(tela)
    await clicarEmEnviar(tela)

    expect(vi.mocked(abrirTicket).mock.calls).toEqual([
      [
        {
          titulo: 'Nota fiscal não é emitida',
          descricao: 'A venda de sementes não gera a nota.\nComeçou hoje cedo.',
          modulo: 'ReceituarioAgronomico',
          prioridade: 'Critica',
        },
      ],
    ])
    expect(router.currentRoute.value.fullPath).toBe('/tickets/15')
    expect(detalharTicket).toHaveBeenCalledWith(15)
    expect(tela.get('h1').text()).toBe('Nota fiscal não é emitida')
  })

  it('mostra os quatro erros do formulário vazio, cada um ao lado do seu campo', async () => {
    vi.mocked(abrirTicket).mockRejectedValue(
      erroDaApi(400, {
        errors: {
          // Vazio, o título falha nas duas regras, e a API manda as duas mensagens.
          titulo: ['O título é obrigatório.', 'O título deve ter de 5 a 120 caracteres.'],
          descricao: ['A descrição é obrigatória.'],
          prioridade: ['A prioridade é obrigatória.'],
          modulo: ['O módulo é obrigatório.'],
        },
      }),
    )
    const tela = await abrirTela()

    await clicarEmEnviar(tela)

    expect(abrirTicket).toHaveBeenCalledWith({ titulo: '', descricao: '', modulo: null, prioridade: null })
    expect(errosAoLadoDe(tela, 'titulo')).toEqual([
      'O título é obrigatório.',
      'O título deve ter de 5 a 120 caracteres.',
    ])
    expect(errosAoLadoDe(tela, 'descricao')).toEqual(['A descrição é obrigatória.'])
    expect(errosAoLadoDe(tela, 'modulo')).toEqual(['O módulo é obrigatório.'])
    expect(errosAoLadoDe(tela, 'prioridade')).toEqual(['A prioridade é obrigatória.'])
    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(router.currentRoute.value.fullPath).toBe('/tickets/novo')
  })

  it('volta a mandar null quando a pessoa desfaz a escolha', async () => {
    vi.mocked(abrirTicket).mockResolvedValue(ticketAberto)
    vi.mocked(detalharTicket).mockResolvedValue(ticketAberto)
    const tela = await abrirTela()
    await preencher(tela)

    await tela.findAll('#modulo option')[0]!.setValue()
    await tela.findAll('#prioridade option')[0]!.setValue()
    await clicarEmEnviar(tela)

    expect(vi.mocked(abrirTicket).mock.lastCall?.[0]).toMatchObject({ modulo: null, prioridade: null })
  })

  it('não abre outro chamado com um segundo clique antes da resposta', async () => {
    let responder = (_ticket: TicketResponse) => {}
    vi.mocked(abrirTicket).mockReturnValue(
      new Promise((resolve) => {
        responder = resolve
      }),
    )
    vi.mocked(detalharTicket).mockResolvedValue(ticketAberto)
    const tela = await abrirTela()
    await preencher(tela)

    await clicarEmEnviar(tela)
    await clicarEmEnviar(tela)

    expect(tela.get<HTMLButtonElement>('button[type="submit"]').element.disabled).toBe(true)
    expect(tela.get('button[type="submit"]').text()).toBe('Abrindo...')
    expect(abrirTicket).toHaveBeenCalledTimes(1)

    responder(ticketAberto)
    await flushPromises()
    expect(router.currentRoute.value.fullPath).toBe('/tickets/15')
  })

  it('mantém o que foi digitado quando a API não responde, e deixa tentar de novo', async () => {
    vi.mocked(abrirTicket).mockRejectedValueOnce({ isAxiosError: true }).mockResolvedValueOnce(ticketAberto)
    vi.mocked(detalharTicket).mockResolvedValue(ticketAberto)
    const tela = await abrirTela()
    await preencher(tela)

    await clicarEmEnviar(tela)

    expect(tela.get('[role="alert"]').text()).toBe(
      'Não foi possível falar com o servidor. Tente de novo em instantes.',
    )
    expect(lerCampos(tela)).toEqual({
      titulo: 'Nota fiscal não é emitida',
      descricao: 'A venda de sementes não gera a nota.\nComeçou hoje cedo.',
      modulo: 'ReceituarioAgronomico',
      prioridade: 'Critica',
    })

    await clicarEmEnviar(tela)

    expect(router.currentRoute.value.fullPath).toBe('/tickets/15')
  })

  it('apaga os erros anteriores ao enviar de novo', async () => {
    vi.mocked(abrirTicket)
      .mockRejectedValueOnce(erroDaApi(400, { errors: { titulo: ['O título é obrigatório.'] } }))
      .mockReturnValueOnce(new Promise(() => {}))
    const tela = await abrirTela()
    await clicarEmEnviar(tela)
    expect(tela.find('.erro').exists()).toBe(true)

    await clicarEmEnviar(tela)

    expect(tela.find('.erro').exists()).toBe(false)
  })

  it('mostra o tamanho aceito do título antes do erro', async () => {
    const tela = await abrirTela()

    expect(tela.get('#titulo-dica').text()).toBe('De 5 a 120 caracteres.')
    expect(tela.get('#titulo').attributes('aria-describedby')).toBe('titulo-dica')
  })

  it('liga os erros aos campos e leva o foco ao primeiro da tela, não ao primeiro da resposta', async () => {
    vi.mocked(abrirTicket).mockRejectedValue(
      erroDaApi(400, {
        errors: {
          prioridade: ['A prioridade é obrigatória.'],
          modulo: ['O módulo é obrigatório.'],
          descricao: ['A descrição é obrigatória.'],
        },
      }),
    )
    const tela = await abrirTela()

    await clicarEmEnviar(tela)

    expect(tela.get('#titulo').attributes('aria-invalid')).toBeUndefined()
    for (const campo of ['descricao', 'modulo', 'prioridade']) {
      expect(tela.get(`#${campo}`).attributes('aria-invalid')).toBe('true')
      expect(tela.get(`#${campo}`).attributes('aria-describedby')).toBe(tela.get(`#${campo} ~ .erro`).attributes('id'))
    }
    expect(document.activeElement?.id).toBe('descricao')
  })
})
