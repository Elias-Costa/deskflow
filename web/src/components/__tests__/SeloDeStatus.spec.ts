import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'

import SeloDeStatus from '@/components/SeloDeStatus.vue'
import type { StatusTicket } from '@/types/api'

const textos: { status: StatusTicket; texto: string }[] = [
  { status: 'Aberto', texto: 'Aberto' },
  { status: 'EmAtendimento', texto: 'Em atendimento' },
  { status: 'AguardandoCliente', texto: 'Aguardando cliente' },
  { status: 'Resolvido', texto: 'Resolvido' },
  { status: 'Fechado', texto: 'Fechado' },
]

describe('selo de status', () => {
  it.each(textos)('mostra só "$texto" quando o chamado não está atrasado', ({ status, texto }) => {
    const selo = mount(SeloDeStatus, { props: { status, atrasado: false } })

    expect(selo.text()).toBe(texto)
  })

  it('mostra o status e a palavra do atraso quando o chamado está atrasado', () => {
    const selo = mount(SeloDeStatus, { props: { status: 'EmAtendimento', atrasado: true } })

    expect(selo.get('.status').text()).toBe('Em atendimento')
    expect(selo.get('.atraso').text()).toBe('Atrasado')
  })
})
