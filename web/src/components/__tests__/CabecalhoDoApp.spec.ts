import { beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { flushPromises, mount } from '@vue/test-utils'

import CabecalhoDoApp from '@/components/CabecalhoDoApp.vue'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

function montarCabecalho() {
  return mount(CabecalhoDoApp, { global: { plugins: [router] } })
}

describe('cabeçalho', () => {
  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    await router.push('/login')
  })

  it('não aparece sem sessão', () => {
    const cabecalho = montarCabecalho()

    expect(cabecalho.find('header').exists()).toBe(false)
  })

  it('mostra o nome de quem entrou', () => {
    useSessaoStore().entrar(acesso)

    const cabecalho = montarCabecalho()

    expect(cabecalho.get('header').text()).toContain('Ana Souza')
  })

  it.each([
    { perfil: 'Cliente', menu: [['Chamados', '/tickets']] },
    {
      perfil: 'Agente',
      menu: [
        ['Chamados', '/tickets'],
        ['Painel', '/painel'],
      ],
    },
    {
      perfil: 'Admin',
      menu: [
        ['Chamados', '/tickets'],
        ['Painel', '/painel'],
        ['Usuários', '/usuarios'],
      ],
    },
  ] as const)('mostra o menu do perfil $perfil', ({ perfil, menu }) => {
    useSessaoStore().entrar({ ...acesso, perfil })

    const cabecalho = montarCabecalho()

    const itens = cabecalho.findAll('nav a').map((link) => [link.text(), link.attributes('href')])
    expect(itens).toEqual(menu)
  })

  it('apaga a sessão e vai ao login ao sair', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    await router.push('/tickets')
    const cabecalho = montarCabecalho()

    await cabecalho.get('button').trigger('click')
    await flushPromises()

    expect(localStorage.getItem('deskflow.sessao')).toBeNull()
    expect(sessao.estaAutenticado).toBe(false)
    expect(router.currentRoute.value.path).toBe('/login')
    expect(cabecalho.find('header').exists()).toBe(false)
  })
})
