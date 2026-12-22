import { beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'

import AcoesDoTicket from '@/components/AcoesDoTicket.vue'
import { useSessaoStore } from '@/stores/sessao'
import type { Perfil, PessoaResponse, StatusTicket } from '@/types/api'

const ana: PessoaResponse = { id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10', nome: 'Ana Souza' }
// Tem o mesmo nome de propósito: quem diz se o chamado é de outra pessoa é o Id.
const outraAna: PessoaResponse = { id: 'c3b7e9d4-52a8-4f61-8e0b-6d9f1a7c2e35', nome: 'Ana Souza' }

function entrarComo(perfil: Perfil) {
  useSessaoStore().entrar({ token: 'token-de-teste', ...ana, perfil })
}

function montar(status: StatusTicket, responsavel: PessoaResponse | null, executando = false) {
  return mount(AcoesDoTicket, { props: { status, responsavel, executando } })
}

function lerAcoes(acoes: VueWrapper): string[] {
  return acoes.findAll('button').map((botao) => botao.text())
}

describe('ações do chamado', () => {
  beforeEach(() => {
    localStorage.clear()
    setActivePinia(createPinia())
  })

  it.each<{ caso: string; status: StatusTicket; responsavel: PessoaResponse | null; esperadas: string[] }>([
    { caso: 'aberto', status: 'Aberto', responsavel: null, esperadas: ['Assumir', 'Fechar'] },
    {
      caso: 'em atendimento com a própria pessoa',
      status: 'EmAtendimento',
      responsavel: ana,
      esperadas: ['Aguardar cliente', 'Resolver'],
    },
    {
      caso: 'em atendimento com outra pessoa de mesmo nome',
      status: 'EmAtendimento',
      responsavel: outraAna,
      esperadas: ['Assumir para mim', 'Aguardar cliente', 'Resolver'],
    },
    {
      caso: 'aguardando o cliente com a própria pessoa',
      status: 'AguardandoCliente',
      responsavel: ana,
      esperadas: ['Retomar atendimento', 'Resolver'],
    },
    {
      caso: 'aguardando o cliente com outra pessoa de mesmo nome',
      status: 'AguardandoCliente',
      responsavel: outraAna,
      esperadas: ['Assumir para mim', 'Retomar atendimento', 'Resolver'],
    },
    // Um resolvido não pode ser assumido, nem quando é de outra pessoa (RN-04).
    { caso: 'resolvido', status: 'Resolvido', responsavel: outraAna, esperadas: ['Reabrir', 'Fechar'] },
    { caso: 'fechado', status: 'Fechado', responsavel: outraAna, esperadas: [] },
  ])('mostra ao atendente só as ações possíveis no chamado $caso', ({ status, responsavel, esperadas }) => {
    entrarComo('Agente')

    expect(lerAcoes(montar(status, responsavel))).toEqual(esperadas)
  })

  it.each<{ status: StatusTicket; responsavel: PessoaResponse | null; principal: string }>([
    { status: 'Aberto', responsavel: null, principal: 'Assumir' },
    { status: 'EmAtendimento', responsavel: ana, principal: 'Resolver' },
    { status: 'EmAtendimento', responsavel: outraAna, principal: 'Resolver' },
    { status: 'AguardandoCliente', responsavel: ana, principal: 'Retomar atendimento' },
    { status: 'AguardandoCliente', responsavel: outraAna, principal: 'Retomar atendimento' },
    { status: 'Resolvido', responsavel: outraAna, principal: 'Fechar' },
  ])(
    'destaca só $principal no chamado com status $status e responsável $responsavel.id',
    ({ status, responsavel, principal }) => {
      entrarComo('Agente')

      const destacadas = montar(status, responsavel).findAll('button.principal')

      expect(destacadas.map((botao) => botao.text())).toEqual([principal])
    },
  )

  it('mostra as ações também ao Admin', () => {
    entrarComo('Admin')

    expect(lerAcoes(montar('Aberto', null))).toEqual(['Assumir', 'Fechar'])
  })

  it.each<StatusTicket>(['Aberto', 'EmAtendimento', 'AguardandoCliente', 'Resolvido', 'Fechado'])(
    'não mostra nenhuma ação ao cliente no chamado com status %s',
    (status) => {
      entrarComo('Cliente')

      expect(lerAcoes(montar(status, outraAna))).toEqual([])
    },
  )

  // O substituto do jsdom não move o foco. O atributo é o que diz ao navegador por onde começar.
  it('começa a confirmação do fechamento em Cancelar', async () => {
    entrarComo('Agente')
    const acoes = montar('Aberto', null)

    await acoes.findAll('button').find((botao) => botao.text() === 'Fechar')!.trigger('click')

    expect(acoes.get('dialog [autofocus]').text()).toBe('Cancelar')
  })

  it('desabilita todas as ações enquanto uma está em andamento', () => {
    entrarComo('Agente')

    const botoes = montar('EmAtendimento', outraAna, true).findAll('button')

    expect(botoes.map((botao) => botao.element.disabled)).toEqual([true, true, true])
  })
})
