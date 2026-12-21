import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'

import FiltrosDaLista from '@/components/FiltrosDaLista.vue'
import type { FiltrosDeTickets } from '@/types/api'

function montar(filtros: FiltrosDeTickets) {
  return mount(FiltrosDaLista, { props: { filtros } })
}

describe('filtros da lista', () => {
  it.each([
    {
      campo: 'status',
      rotulo: 'Status',
      opcoes: ['Todos', 'Aberto', 'Em atendimento', 'Aguardando cliente', 'Resolvido', 'Fechado'],
    },
    { campo: 'prioridade', rotulo: 'Prioridade', opcoes: ['Todas', 'Baixa', 'Média', 'Alta', 'Crítica'] },
    {
      campo: 'modulo',
      rotulo: 'Módulo',
      opcoes: ['Todos', 'Vendas', 'Estoque', 'Fiscal', 'Financeiro', 'Receituário agronômico', 'Outro'],
    },
  ])('mostra o rótulo e as opções de $rotulo, a primeira delas sem filtro', ({ campo, rotulo, opcoes }) => {
    const filtros = montar({ somenteAtrasados: false })
    const lista = filtros.get<HTMLSelectElement>(`#${campo}`)

    expect(filtros.get(`label[for="${campo}"]`).text()).toBe(rotulo)
    expect(lista.findAll('option').map((opcao) => opcao.text())).toEqual(opcoes)
    expect(lista.element.value).toBe('')
  })

  it('mostra o rótulo de "Somente atrasados", que começa desmarcado', () => {
    const filtros = montar({ somenteAtrasados: false })

    expect(filtros.get('label[for="somenteAtrasados"]').text()).toBe('Somente atrasados')
    expect(filtros.get<HTMLInputElement>('#somenteAtrasados').element.checked).toBe(false)
  })

  it('pede a mudança de um filtro sem perder os outros', async () => {
    const filtros = montar({ status: 'Aberto', modulo: 'Fiscal', somenteAtrasados: true })

    await filtros.get('#prioridade').setValue('Alta')
    await filtros.get('#status').setValue('')

    expect(filtros.emitted('mudar')).toEqual([
      [{ status: 'Aberto', prioridade: 'Alta', modulo: 'Fiscal', somenteAtrasados: true }],
      [{ modulo: 'Fiscal', somenteAtrasados: true }],
    ])
  })
})
