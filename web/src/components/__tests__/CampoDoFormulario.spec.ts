import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'

import CampoDoFormulario from '@/components/CampoDoFormulario.vue'

function montar(props: { dica?: string; erros?: string[] } = {}) {
  return mount(CampoDoFormulario, {
    props: { id: 'titulo', rotulo: 'Título', ...props },
    slots: { default: '<template #default="{ atributos }"><input v-bind="atributos" /></template>' },
  })
}

describe('campo do formulário', () => {
  it('liga o rótulo ao campo e não o marca quando não há dica nem erro', () => {
    const campo = montar()

    expect(campo.get('label').attributes('for')).toBe('titulo')
    expect(campo.get('input').attributes()).toEqual({ id: 'titulo' })
    expect(campo.find('.dica').exists()).toBe(false)
    expect(campo.find('.erro').exists()).toBe(false)
  })

  it('liga a dica ao campo sem o marcar como inválido', () => {
    const campo = montar({ dica: 'De 5 a 120 caracteres.' })

    expect(campo.get('#titulo-dica').text()).toBe('De 5 a 120 caracteres.')
    expect(campo.get('input').attributes('aria-describedby')).toBe('titulo-dica')
    expect(campo.get('input').attributes('aria-invalid')).toBeUndefined()
  })

  it('liga a dica e cada um dos erros ao campo inválido, e desfaz quando os erros somem', async () => {
    const campo = montar({ dica: 'De 5 a 120 caracteres.', erros: ['O título é obrigatório.', 'O título é curto.'] })

    expect(campo.get('input').attributes('aria-invalid')).toBe('true')
    expect(campo.get('input').attributes('aria-describedby')).toBe('titulo-dica titulo-erro-0 titulo-erro-1')
    expect(campo.get('#titulo-erro-0').text()).toBe('O título é obrigatório.')
    expect(campo.get('#titulo-erro-1').text()).toBe('O título é curto.')

    await campo.setProps({ erros: undefined })

    expect(campo.get('input').attributes('aria-invalid')).toBeUndefined()
    expect(campo.get('input').attributes('aria-describedby')).toBe('titulo-dica')
  })
})
