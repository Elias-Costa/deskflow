import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { AxiosError } from 'axios'
import type { AxiosResponse, InternalAxiosRequestConfig } from 'axios'

import { entrar } from '@/api/auth'
import { http } from '@/api/http'
import { consultarPainel } from '@/api/painel'
import {
  abrirTicket,
  alterarStatusDoTicket,
  assumirTicket,
  comentarTicket,
  detalharTicket,
  listarTickets,
} from '@/api/tickets'
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const CHAVE = 'deskflow.sessao'

const acesso: AcessoResponse = {
  token: 'token-de-teste',
  id: '0f8a1c52-6b1d-4e0e-9a57-2c4b7d3e8f10',
  nome: 'Ana Souza',
  perfil: 'Cliente',
}

const adapterOriginal = http.defaults.adapter

let requisicaoEnviada: InternalAxiosRequestConfig | undefined

// Faz o papel da API: guarda a requisição como sairia para a rede, já depois do interceptor.
async function adapterFalso(config: InternalAxiosRequestConfig): Promise<AxiosResponse> {
  requisicaoEnviada = config

  return { data: null, status: 200, statusText: 'OK', headers: {}, config }
}

// No Axios, quem transforma o status em erro é o adapter. Por isso o falso precisa lançar, em vez de devolver a resposta.
function recusar(config: InternalAxiosRequestConfig, status: number): never {
  const resposta: AxiosResponse = { data: null, status, statusText: '', headers: {}, config }

  throw new AxiosError('A API recusou a requisição', undefined, config, undefined, resposta)
}

describe('chamadas à API', () => {
  beforeEach(async () => {
    localStorage.clear()
    setActivePinia(createPinia())
    await router.push('/login')
    requisicaoEnviada = undefined
    http.defaults.adapter = adapterFalso
  })

  afterEach(() => {
    http.defaults.adapter = adapterOriginal
  })

  it('leva o token no cabeçalho quando há sessão', async () => {
    useSessaoStore().entrar(acesso)

    await http.get('/api/tickets')

    expect(requisicaoEnviada?.headers.get('Authorization')).toBe('Bearer token-de-teste')
  })

  it('não leva o cabeçalho quando não há sessão', async () => {
    await http.get('/api/tickets')

    // Sem esta linha, o teste passaria mesmo que a requisição nem chegasse a sair.
    expect(requisicaoEnviada).toBeDefined()
    expect(requisicaoEnviada?.headers.has('Authorization')).toBe(false)
  })

  it('manda os filtros da lista com os nomes da API, sem os que ficaram em branco', async () => {
    await listarTickets(2, {
      status: 'EmAtendimento',
      modulo: 'Fiscal',
      busca: 'nota & boleto',
      somenteAtrasados: true,
    })

    const [, query] = http.getUri(requisicaoEnviada).split('?')
    expect(query).toBe('pagina=2&status=EmAtendimento&modulo=Fiscal&busca=nota+%26+boleto&somenteAtrasados=true')

    await listarTickets(1, { status: undefined, somenteAtrasados: false })

    const [, querySemFiltro] = http.getUri(requisicaoEnviada).split('?')
    expect(querySemFiltro).toBe('pagina=1&somenteAtrasados=false')
  })

  it('pede os números do painel', async () => {
    await consultarPainel()

    expect(requisicaoEnviada?.method).toBe('get')
    expect(requisicaoEnviada?.url).toBe('/api/painel')
  })

  it('pede o chamado pelo número', async () => {
    await detalharTicket(7)

    expect(requisicaoEnviada?.method).toBe('get')
    expect(requisicaoEnviada?.url).toBe('/api/tickets/7')
  })

  it('manda o chamado novo com null, e não sem o campo, na opção que ninguém escolheu', async () => {
    await abrirTicket({ titulo: 'Nota fiscal rejeitada', descricao: 'Erro ao emitir.', modulo: 'Fiscal', prioridade: null })

    expect(requisicaoEnviada?.method).toBe('post')
    expect(requisicaoEnviada?.url).toBe('/api/tickets')
    expect(JSON.parse(requisicaoEnviada?.data)).toEqual({
      titulo: 'Nota fiscal rejeitada',
      descricao: 'Erro ao emitir.',
      modulo: 'Fiscal',
      prioridade: null,
    })
  })

  it('manda o comentário ao chamado pelo número', async () => {
    await comentarTicket(7, { texto: 'O erro voltou.' })

    expect(requisicaoEnviada?.method).toBe('post')
    expect(requisicaoEnviada?.url).toBe('/api/tickets/7/comentarios')
    expect(JSON.parse(requisicaoEnviada?.data)).toEqual({ texto: 'O erro voltou.' })
  })

  it('assume o chamado pela rota própria, sem corpo', async () => {
    await assumirTicket(7)

    expect(requisicaoEnviada?.method).toBe('post')
    expect(requisicaoEnviada?.url).toBe('/api/tickets/7/assumir')
    // Quem assume é a pessoa do token, e por isso nada vai no corpo.
    expect(requisicaoEnviada?.data).toBeUndefined()
  })

  it('manda o status novo ao chamado pelo número', async () => {
    await alterarStatusDoTicket(7, { status: 'AguardandoCliente' })

    expect(requisicaoEnviada?.method).toBe('patch')
    expect(requisicaoEnviada?.url).toBe('/api/tickets/7/status')
    expect(JSON.parse(requisicaoEnviada?.data)).toEqual({ status: 'AguardandoCliente' })
  })

  it('apaga a sessão e leva ao login, com a tela atual, quando a API recusa o token', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    await router.push('/tickets?pagina=2')
    http.defaults.adapter = async (config) => recusar(config, 401)

    // O erro continua chegando a quem fez a chamada.
    await expect(http.get('/api/tickets')).rejects.toMatchObject({ response: { status: 401 } })

    expect(localStorage.getItem(CHAVE)).toBeNull()
    expect(sessao.estaAutenticado).toBe(false)
    expect(router.currentRoute.value.path).toBe('/login')
    expect(router.currentRoute.value.query.redirect).toBe('/tickets?pagina=2')
  })

  it('mantém a tela pedida quando outra chamada da mesma tela é recusada depois', async () => {
    useSessaoStore().entrar(acesso)
    await router.push('/tickets')
    let liberarAtrasada = () => {}
    const espera = new Promise<void>((resolve) => {
      liberarAtrasada = resolve
    })
    http.defaults.adapter = async (config) => {
      if (config.url === '/api/tickets/1') {
        await espera
      }
      return recusar(config, 401)
    }

    const atrasada = http.get('/api/tickets/1')
    await expect(http.get('/api/tickets')).rejects.toBeDefined()
    liberarAtrasada()
    await expect(atrasada).rejects.toBeDefined()

    expect(router.currentRoute.value.fullPath).toBe('/login?redirect=/tickets')
  })

  it('não trata a senha errada como sessão vencida, mesmo com uma sessão guardada', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    http.defaults.adapter = async (config) => recusar(config, 401)

    await expect(entrar({ email: 'ana@empresa.com', senha: 'errada' })).rejects.toMatchObject({
      response: { status: 401 },
    })

    expect(sessao.acesso).toEqual(acesso)
    expect(localStorage.getItem(CHAVE)).not.toBeNull()
    expect(router.currentRoute.value.fullPath).toBe('/login')
  })

  it('não troca de tela quando a requisição recusada não levou o token', async () => {
    await router.push('/cadastro')
    http.defaults.adapter = async (config) => recusar(config, 401)

    await expect(http.get('/api/tickets')).rejects.toBeDefined()

    expect(router.currentRoute.value.fullPath).toBe('/cadastro')
  })

  it('não apaga a sessão nova quando a recusa é do token anterior', async () => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    const acessoNovo: AcessoResponse = { ...acesso, token: 'token-novo' }
    // A pessoa entra de novo enquanto a chamada com o token anterior ainda está sem resposta.
    http.defaults.adapter = async (config) => {
      sessao.entrar(acessoNovo)
      return recusar(config, 401)
    }

    await expect(http.get('/api/tickets')).rejects.toBeDefined()

    expect(sessao.acesso).toEqual(acessoNovo)
    expect(router.currentRoute.value.fullPath).toBe('/login')
  })

  it.each([403, 404])('mantém a sessão e a tela quando a API responde %i', async (status) => {
    const sessao = useSessaoStore()
    sessao.entrar(acesso)
    await router.push('/tickets')
    http.defaults.adapter = async (config) => recusar(config, status)

    await expect(http.get('/api/tickets/1')).rejects.toMatchObject({ response: { status } })

    expect(sessao.acesso).toEqual(acesso)
    expect(localStorage.getItem(CHAVE)).not.toBeNull()
    expect(router.currentRoute.value.fullPath).toBe('/tickets')
  })
})
