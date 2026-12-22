import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'
import { RouterView } from 'vue-router'

import { listarTickets } from '@/api/tickets'
import { listarUsuarios } from '@/api/usuarios'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse, UsuarioResponse } from '@/types/api'

vi.mock('@/api/tickets')
vi.mock('@/api/usuarios')

const carla: AcessoResponse = {
  token: 'token-de-teste',
  id: '3b9f6d10-8e24-4c7a-a1f5-5d0c2e7b4a96',
  nome: 'Carla Mendes',
  perfil: 'Admin',
}

const outroAdmin: AcessoResponse = {
  token: 'token-de-outra-pessoa',
  id: 'c4a81e57-2f90-4d36-8b7e-6e1d9a3f5c02',
  nome: 'Diego Rocha',
  perfil: 'Admin',
}

const usuarios: UsuarioResponse[] = [
  { id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10', nome: 'Ana Souza', email: 'ana@empresa.com', perfil: 'Agente' },
  { id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738', nome: 'Bruno Lima', email: 'bruno@empresa.com', perfil: 'Cliente' },
  { id: carla.id, nome: carla.nome, email: 'carla@empresa.com', perfil: 'Admin' },
]

const usuarioNovo: UsuarioResponse = {
  id: outroAdmin.id,
  nome: outroAdmin.nome,
  email: 'diego@empresa.com',
  perfil: 'Admin',
}

// Monta a tela pela rota, e não direto, para conferir também que o endereço leva a ela e que a troca de endereço a tira.
async function abrirTela() {
  await router.push('/usuarios')
  const tela = mount(RouterView, { global: { plugins: [router] } })
  await flushPromises()

  return tela
}

// Deixa a próxima chamada sem resposta até o teste chamar a função devolvida.
function segurarProximaResposta() {
  let responder = (_usuarios: UsuarioResponse[]) => {}
  vi.mocked(listarUsuarios).mockReturnValueOnce(
    new Promise((resolve) => {
      responder = resolve
    }),
  )

  return (lista: UsuarioResponse[]) => responder(lista)
}

function lerLinhas(tela: VueWrapper): string[][] {
  return tela.findAll('tbody tr').map((linha) => linha.findAll('td').map((dado) => dado.text()))
}

describe('tela de usuários', () => {
  // O router é o mesmo em todos os testes. Sem desmontar, a tela de um teste reagiria à troca de endereço do seguinte.
  enableAutoUnmount(afterEach)

  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    await router.push('/login')
    useSessaoStore().entrar(carla)
    vi.mocked(listarUsuarios).mockReset()
    // Quem deixa de poder ver os usuários vai aos chamados, e a tela deles busca a lista ao abrir.
    vi.mocked(listarTickets).mockResolvedValue({ itens: [], total: 0, pagina: 1, tamanhoPagina: 20, totalPaginas: 0 })
  })

  it('avisa que está carregando só até a API responder', async () => {
    const responder = segurarProximaResposta()

    const tela = await abrirTela()
    expect(tela.text()).toContain('Carregando usuários...')
    expect(tela.find('table').exists()).toBe(false)

    responder(usuarios)
    await flushPromises()
    expect(tela.text()).not.toContain('Carregando')
    expect(tela.find('table').exists()).toBe(true)
  })

  it('mostra o nome, o e-mail e o perfil de cada pessoa, na ordem da API', async () => {
    vi.mocked(listarUsuarios).mockResolvedValue(usuarios)

    const tela = await abrirTela()

    expect(listarUsuarios).toHaveBeenCalledOnce()
    expect(tela.findAll('th').map((coluna) => coluna.text())).toEqual(['Nome', 'E-mail', 'Perfil'])
    expect(lerLinhas(tela)).toEqual([
      ['Ana Souza', 'ana@empresa.com', 'Agente'],
      ['Bruno Lima', 'bruno@empresa.com', 'Cliente'],
      ['Carla Mendes', 'carla@empresa.com', 'Admin'],
    ])
  })

  it('mostra a mensagem da API, e nenhuma pessoa, quando ela recusa', async () => {
    // Imita o erro que as funções de api/ deixam passar. O Axios marca os seus com isAxiosError.
    vi.mocked(listarUsuarios).mockRejectedValue({
      isAxiosError: true,
      response: { status: 403, data: { detail: 'Você não tem permissão para fazer isso.' } },
    })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe('Você não tem permissão para fazer isso.')
    expect(tela.text()).not.toContain('Carregando')
    expect(tela.find('table').exists()).toBe(false)
  })

  it('mostra uma mensagem própria quando a API não responde', async () => {
    vi.mocked(listarUsuarios).mockRejectedValue({ isAxiosError: true })

    const tela = await abrirTela()

    expect(tela.get('[role="alert"]').text()).toBe(
      'Não foi possível falar com o servidor. Tente de novo em instantes.',
    )
  })

  it('busca a lista de novo quando outro admin entra, sem deixar a anterior na tela', async () => {
    vi.mocked(listarUsuarios).mockResolvedValueOnce(usuarios)
    const tela = await abrirTela()
    const responder = segurarProximaResposta()

    useSessaoStore().entrar(outroAdmin)
    await flushPromises()
    expect(listarUsuarios).toHaveBeenCalledTimes(2)
    expect(tela.text()).toContain('Carregando usuários...')
    expect(tela.find('table').exists()).toBe(false)

    responder([usuarioNovo])
    await flushPromises()
    expect(lerLinhas(tela)).toEqual([['Diego Rocha', 'diego@empresa.com', 'Admin']])
    expect(router.currentRoute.value.fullPath).toBe('/usuarios')
  })

  it('apaga o erro da pessoa anterior quando outro admin entra', async () => {
    vi.mocked(listarUsuarios).mockRejectedValueOnce({ isAxiosError: true }).mockResolvedValueOnce([usuarioNovo])
    const tela = await abrirTela()

    useSessaoStore().entrar(outroAdmin)
    await flushPromises()

    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(lerLinhas(tela)).toHaveLength(1)
  })

  it('ignora a lista pedida pelo admin anterior quando ela chega depois da troca', async () => {
    const responderAtrasada = segurarProximaResposta()
    vi.mocked(listarUsuarios).mockResolvedValueOnce([usuarioNovo])
    const tela = await abrirTela()
    useSessaoStore().entrar(outroAdmin)
    await flushPromises()

    responderAtrasada(usuarios)
    await flushPromises()

    expect(lerLinhas(tela)).toEqual([['Diego Rocha', 'diego@empresa.com', 'Admin']])
  })

  it('ignora o erro do pedido do admin anterior quando ele chega depois da troca', async () => {
    let recusarAtrasada = (_erro: unknown) => {}
    vi.mocked(listarUsuarios)
      .mockReturnValueOnce(
        new Promise((_resolve, reject) => {
          recusarAtrasada = reject
        }),
      )
      .mockResolvedValueOnce([usuarioNovo])
    const tela = await abrirTela()
    useSessaoStore().entrar(outroAdmin)
    await flushPromises()

    recusarAtrasada({ isAxiosError: true })
    await flushPromises()

    expect(tela.find('[role="alert"]').exists()).toBe(false)
    expect(lerLinhas(tela)).toHaveLength(1)
  })

  it.each(['Cliente', 'Agente'] as const)(
    'vai aos chamados, sem buscar os usuários, quando quem entra é %s',
    async (perfil) => {
      vi.mocked(listarUsuarios).mockResolvedValueOnce(usuarios)
      const tela = await abrirTela()

      useSessaoStore().entrar({ ...outroAdmin, perfil })
      await flushPromises()

      expect(listarUsuarios).toHaveBeenCalledOnce()
      expect(router.currentRoute.value.fullPath).toBe('/tickets')
      expect(tela.text()).not.toContain('ana@empresa.com')
    },
  )

  it('vai aos chamados quando a própria pessoa entra de novo e já não é admin', async () => {
    vi.mocked(listarUsuarios).mockResolvedValueOnce(usuarios)
    await abrirTela()

    useSessaoStore().entrar({ ...carla, token: 'token-novo', perfil: 'Agente' })
    await flushPromises()

    expect(listarUsuarios).toHaveBeenCalledOnce()
    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })

  it('não busca nada nem troca de tela quando a pessoa sai', async () => {
    vi.mocked(listarUsuarios).mockResolvedValueOnce(usuarios)
    await abrirTela()

    useSessaoStore().sair()
    await flushPromises()

    expect(listarUsuarios).toHaveBeenCalledOnce()
    // Quem leva ao login é o Sair ou o App. Se a tela também trocasse o endereço, o login perderia a tela pedida.
    expect(router.currentRoute.value.fullPath).toBe('/usuarios')
  })
})
