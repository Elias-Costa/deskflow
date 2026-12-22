import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'

import BuscaDaLista from '@/components/BuscaDaLista.vue'
import type { FiltrosDeTickets } from '@/types/api'

function montar(filtros: FiltrosDeTickets, erros?: string[]) {
  return mount(BuscaDaLista, { props: { filtros, erros } })
}

describe('busca da lista', () => {
  it('mostra o rótulo, o botão e o campo vazio quando não há busca', () => {
    const busca = montar({ somenteAtrasados: false })

    expect(busca.get('label[for="busca"]').text()).toBe('Buscar no título e na descrição')
    expect(busca.get<HTMLInputElement>('#busca').element.value).toBe('')
    expect(busca.get('button[type="submit"]').text()).toBe('Buscar')
    expect(busca.find('.erro').exists()).toBe(false)
  })

  it('só pede a busca ao enviar, sem perder os outros filtros', async () => {
    const busca = montar({ status: 'Aberto', modulo: 'Fiscal', somenteAtrasados: true })

    await busca.get('#busca').setValue('nota fiscal')
    expect(busca.emitted('mudar')).toBeUndefined()

    await busca.get('form').trigger('submit')
    expect(busca.emitted('mudar')).toEqual([
      [{ status: 'Aberto', modulo: 'Fiscal', busca: 'nota fiscal', somenteAtrasados: true }],
    ])
  })

  it('pede a lista sem busca ao enviar o campo vazio', async () => {
    const busca = montar({ busca: 'nota', somenteAtrasados: false })

    await busca.get('#busca').setValue('')
    await busca.get('form').trigger('submit')

    expect(busca.emitted('mudar')).toEqual([[{ busca: undefined, somenteAtrasados: false }]])
  })

  it('troca o texto do campo quando a busca muda por fora', async () => {
    const busca = montar({ busca: 'nota', somenteAtrasados: false })
    const campo = busca.get<HTMLInputElement>('#busca').element
    expect(campo.value).toBe('nota')

    await busca.setProps({ filtros: { busca: 'estoque', somenteAtrasados: false } })
    expect(campo.value).toBe('estoque')

    await busca.setProps({ filtros: { somenteAtrasados: false } })
    expect(campo.value).toBe('')
  })

  it('não apaga o que está sendo digitado quando muda só outro filtro', async () => {
    const busca = montar({ busca: 'nota', somenteAtrasados: false })
    await busca.get('#busca').setValue('nota fiscal')

    await busca.setProps({ filtros: { busca: 'nota', status: 'Aberto', somenteAtrasados: false } })

    expect(busca.get<HTMLInputElement>('#busca').element.value).toBe('nota fiscal')
  })

  it('mostra os erros da busca e os liga ao campo', () => {
    const busca = montar({ somenteAtrasados: false }, ['A busca deve ter até 120 caracteres.'])

    expect(busca.get('#busca-erro-0').text()).toBe('A busca deve ter até 120 caracteres.')
    expect(busca.get('#busca').attributes('aria-invalid')).toBe('true')
    expect(busca.get('#busca').attributes('aria-describedby')).toBe('busca-erro-0')
  })
})
