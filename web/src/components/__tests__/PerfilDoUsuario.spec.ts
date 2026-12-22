import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'

import { alterarPerfilDoUsuario } from '@/api/usuarios'
import PerfilDoUsuario from '@/components/PerfilDoUsuario.vue'
import type { Perfil, UsuarioResponse } from '@/types/api'

vi.mock('@/api/usuarios')

const bruno: UsuarioResponse = {
  id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738',
  nome: 'Bruno Lima',
  email: 'bruno@empresa.com',
  perfil: 'Cliente',
}

function montar() {
  return mount(PerfilDoUsuario, { props: { usuario: bruno } })
}

function seletor(linha: VueWrapper): HTMLSelectElement {
  return linha.get('select').element
}

async function salvar(linha: VueWrapper, perfil: Perfil) {
  await linha.get('select').setValue(perfil)
  await linha.get('form').trigger('submit')
  await flushPromises()
}

describe('perfil do usuário', () => {
  beforeEach(() => {
    vi.mocked(alterarPerfilDoUsuario).mockReset()
  })

  it('começa no perfil atual e oferece os três', () => {
    const linha = montar()

    expect(seletor(linha).value).toBe('Cliente')
    expect(linha.findAll('option').map((opcao) => opcao.text())).toEqual(['Cliente', 'Agente', 'Admin'])
  })

  it('diz no rótulo do seletor e do botão de quem é o perfil', () => {
    const linha = montar()

    expect(linha.get('select').attributes('aria-label')).toBe('Perfil de Bruno Lima')
    expect(linha.get('button').attributes('aria-label')).toBe('Salvar o perfil de Bruno Lima')
  })

  it('não chama a API ao mudar o seletor', async () => {
    const linha = montar()

    await linha.get('select').setValue('Agente')
    await flushPromises()

    expect(alterarPerfilDoUsuario).not.toHaveBeenCalled()
  })

  it('salva o perfil escolhido, avisa a tela e diz quando ele passa a valer', async () => {
    vi.mocked(alterarPerfilDoUsuario).mockResolvedValue()
    const linha = montar()

    await salvar(linha, 'Agente')

    expect(vi.mocked(alterarPerfilDoUsuario).mock.calls).toEqual([[bruno.id, { perfil: 'Agente' }]])
    expect(linha.emitted('alterado')).toEqual([['Agente']])
    expect(seletor(linha).value).toBe('Agente')
    expect(linha.get('[role="status"]').text()).toBe(
      'Perfil alterado para Agente. Vale a partir do próximo login de Bruno Lima.',
    )
    expect(linha.find('[role="alert"]').exists()).toBe(false)
  })

  it.each([
    {
      caso: 'da API, quando ela recusa',
      erro: { isAxiosError: true, response: { status: 403, data: { detail: 'Você não tem permissão para fazer isso.' } } },
      esperada: 'Você não tem permissão para fazer isso.',
    },
    {
      caso: 'própria, quando a API não responde',
      erro: { isAxiosError: true },
      esperada: 'Não foi possível falar com o servidor. Tente de novo em instantes.',
    },
  ])('mostra a mensagem $caso, volta ao perfil gravado e deixa tentar de novo', async ({ erro, esperada }) => {
    vi.mocked(alterarPerfilDoUsuario).mockRejectedValueOnce(erro).mockResolvedValueOnce()
    const linha = montar()

    await salvar(linha, 'Agente')

    expect(linha.get('[role="alert"]').text()).toBe(esperada)
    expect(linha.get('[role="status"]').text()).toBe('')
    expect(seletor(linha).value).toBe('Cliente')
    expect(linha.emitted('alterado')).toBeUndefined()

    await salvar(linha, 'Agente')

    expect(linha.find('[role="alert"]').exists()).toBe(false)
    expect(linha.emitted('alterado')).toEqual([['Agente']])
  })

  it('desabilita o seletor e o botão até a API responder', async () => {
    let responder = () => {}
    vi.mocked(alterarPerfilDoUsuario).mockReturnValueOnce(
      new Promise((resolve) => {
        responder = resolve
      }),
    )
    const linha = montar()

    await salvar(linha, 'Agente')
    expect(seletor(linha).disabled).toBe(true)
    expect(linha.get('button').element.disabled).toBe(true)

    responder()
    await flushPromises()
    expect(seletor(linha).disabled).toBe(false)
    expect(linha.get('button').element.disabled).toBe(false)
  })

  it('apaga o aviso do sucesso anterior ao salvar de novo', async () => {
    vi.mocked(alterarPerfilDoUsuario)
      .mockResolvedValueOnce()
      .mockReturnValueOnce(new Promise(() => {}))
    const linha = montar()

    await salvar(linha, 'Agente')
    await salvar(linha, 'Admin')

    expect(linha.get('[role="status"]').text()).toBe('')
  })
})
