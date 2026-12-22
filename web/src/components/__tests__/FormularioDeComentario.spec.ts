import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { enableAutoUnmount, flushPromises, mount } from '@vue/test-utils'
import type { VueWrapper } from '@vue/test-utils'

import { comentarTicket } from '@/api/tickets'
import FormularioDeComentario from '@/components/FormularioDeComentario.vue'
import type { ComentarioResponse, ProblemDetails } from '@/types/api'

vi.mock('@/api/tickets')

const comentario: ComentarioResponse = {
  autor: { id: '7d2e4b96-3c8f-4a15-b0d4-91e6f5a2c738', nome: 'Bruno Lima' },
  texto: 'O erro voltou.',
  comentadoEm: '2026-12-21T18:20:00+00:00',
}

// Imita o erro que as funções de api/ deixam passar. O Axios marca os seus com isAxiosError.
function erroDaApi(status: number, problema: ProblemDetails) {
  return { isAxiosError: true, response: { status, data: problema } }
}

// Fora do documento, o clique no botão não enviaria o formulário.
function montar(acaoEmAndamento = false) {
  return mount(FormularioDeComentario, { props: { ticketId: 7, acaoEmAndamento }, attachTo: document.body })
}

function botao(formulario: VueWrapper): HTMLButtonElement {
  return formulario.get<HTMLButtonElement>('button[type="submit"]').element
}

function campo(formulario: VueWrapper): HTMLTextAreaElement {
  return formulario.get<HTMLTextAreaElement>('#comentario').element
}

// Clica pelo próprio elemento, porque o trigger do Vue Test Utils ignora o botão desabilitado por conta dele.
async function clicarEmComentar(formulario: VueWrapper) {
  formulario.get<HTMLButtonElement>('button[type="submit"]').element.click()
  await flushPromises()
}

async function comentar(formulario: VueWrapper, texto: string) {
  await formulario.get('#comentario').setValue(texto)
  await clicarEmComentar(formulario)
}

describe('formulário de comentário', () => {
  enableAutoUnmount(afterEach)

  beforeEach(() => {
    vi.mocked(comentarTicket).mockReset()
  })

  it('mostra o rótulo, o botão e o campo vazio', () => {
    const formulario = montar()

    expect(formulario.get('label[for="comentario"]').text()).toBe('Novo comentário')
    expect(campo(formulario).value).toBe('')
    expect(formulario.get('button[type="submit"]').text()).toBe('Comentar')
    expect(formulario.find('.erro').exists()).toBe(false)
    expect(formulario.find('[role="alert"]').exists()).toBe(false)
  })

  it('manda o texto ao chamado, avisa com o comentário da resposta e esvazia o campo', async () => {
    vi.mocked(comentarTicket).mockResolvedValue(comentario)
    const formulario = montar()

    await comentar(formulario, '  O erro voltou.  ')

    // Quem tira os espaços das pontas é a API. Por isso o aviso leva o texto da resposta, e não o digitado.
    expect(vi.mocked(comentarTicket).mock.calls).toEqual([[7, { texto: '  O erro voltou.  ' }]])
    expect(formulario.emitted('comentado')).toEqual([[comentario]])
    expect(campo(formulario).value).toBe('')
  })

  it('avisa que comentou e devolve o foco ao campo, e tira o aviso no envio seguinte', async () => {
    vi.mocked(comentarTicket).mockResolvedValueOnce(comentario).mockReturnValueOnce(new Promise(() => {}))
    const formulario = montar()
    expect(formulario.get('[role="status"]').text()).toBe('')

    botao(formulario).focus()
    await comentar(formulario, 'O erro voltou.')
    expect(formulario.get('[role="status"]').text()).toBe('Comentário adicionado.')
    expect(document.activeElement).toBe(campo(formulario))

    await comentar(formulario, 'Voltou de novo.')
    expect(formulario.get('[role="status"]').text()).toBe('')
  })

  it('devolve o foco ao campo também no erro que não é dele', async () => {
    vi.mocked(comentarTicket).mockRejectedValue(erroDaApi(422, { detail: 'O chamado está fechado.' }))
    const formulario = montar()

    botao(formulario).focus()
    await comentar(formulario, 'O erro voltou.')

    expect(formulario.get('[role="alert"]').text()).toBe('O chamado está fechado.')
    expect(formulario.get('[role="status"]').text()).toBe('')
    expect(document.activeElement).toBe(campo(formulario))
  })

  it('deixa comentar de novo depois do sucesso', async () => {
    vi.mocked(comentarTicket).mockResolvedValue(comentario)
    const formulario = montar()

    await comentar(formulario, 'O erro voltou.')
    await comentar(formulario, 'Agora em outra nota.')

    expect(vi.mocked(comentarTicket).mock.lastCall).toEqual([7, { texto: 'Agora em outra nota.' }])
    expect(formulario.emitted('comentado')).toHaveLength(2)
  })

  it('mostra o erro do 400 ao lado do campo e mantém o texto', async () => {
    vi.mocked(comentarTicket).mockRejectedValue(
      erroDaApi(400, { errors: { texto: ['O comentário deve ter até 2000 caracteres.'] } }),
    )
    const formulario = montar()
    const textoLongo = 'a'.repeat(2001)

    await comentar(formulario, textoLongo)

    expect(formulario.findAll('#comentario ~ .erro').map((erro) => erro.text())).toEqual([
      'O comentário deve ter até 2000 caracteres.',
    ])
    expect(formulario.find('[role="alert"]').exists()).toBe(false)
    expect(campo(formulario).value).toBe(textoLongo)
    expect(campo(formulario).getAttribute('aria-invalid')).toBe('true')
    expect(campo(formulario).getAttribute('aria-describedby')).toBe(formulario.get('.erro').attributes('id'))
    expect(document.activeElement).toBe(campo(formulario))
    expect(formulario.emitted('comentado')).toBeUndefined()
  })

  it.each([
    {
      caso: 'da API, quando outra pessoa fechou o chamado com a tela aberta',
      erro: erroDaApi(422, { detail: 'Um chamado fechado não recebe comentários.' }),
      esperada: 'Um chamado fechado não recebe comentários.',
    },
    {
      caso: 'própria, quando a API não responde',
      erro: { isAxiosError: true },
      esperada: 'Não foi possível falar com o servidor. Tente de novo em instantes.',
    },
  ])('mostra a mensagem $caso, mantém o texto e deixa tentar de novo', async ({ erro, esperada }) => {
    vi.mocked(comentarTicket).mockRejectedValueOnce(erro).mockResolvedValueOnce(comentario)
    const formulario = montar()

    await comentar(formulario, 'O erro voltou.')

    expect(formulario.get('[role="alert"]').text()).toBe(esperada)
    expect(campo(formulario).value).toBe('O erro voltou.')
    expect(formulario.emitted('comentado')).toBeUndefined()

    await clicarEmComentar(formulario)

    expect(formulario.emitted('comentado')).toEqual([[comentario]])
  })

  it('apaga os erros anteriores ao enviar de novo', async () => {
    vi.mocked(comentarTicket)
      .mockRejectedValueOnce(erroDaApi(400, { errors: { texto: ['O comentário é obrigatório.'] } }))
      .mockRejectedValueOnce({ isAxiosError: true })
      .mockReturnValueOnce(new Promise(() => {}))
    const formulario = montar()

    await clicarEmComentar(formulario)
    expect(formulario.find('.erro').exists()).toBe(true)

    await clicarEmComentar(formulario)
    expect(formulario.find('.erro').exists()).toBe(false)
    expect(formulario.find('[role="alert"]').exists()).toBe(true)

    await clicarEmComentar(formulario)
    expect(formulario.find('[role="alert"]').exists()).toBe(false)
  })

  it('não repete o comentário com um segundo clique, nem deixa mudar o texto, antes da resposta', async () => {
    let responder = (_comentario: ComentarioResponse) => {}
    vi.mocked(comentarTicket).mockReturnValue(
      new Promise((resolve) => {
        responder = resolve
      }),
    )
    const formulario = montar()

    await comentar(formulario, 'O erro voltou.')
    await clicarEmComentar(formulario)

    expect(comentarTicket).toHaveBeenCalledTimes(1)
    expect(formulario.get<HTMLButtonElement>('button[type="submit"]').element.disabled).toBe(true)
    expect(botao(formulario).textContent).toBe('Comentando...')
    expect(campo(formulario).readOnly).toBe(true)

    responder(comentario)
    await flushPromises()

    expect(formulario.emitted('comentado')).toHaveLength(1)
    expect(formulario.get<HTMLButtonElement>('button[type="submit"]').element.disabled).toBe(false)
    expect(botao(formulario).textContent).toBe('Comentar')
    expect(campo(formulario).readOnly).toBe(false)
  })

  it('não comenta enquanto uma ação do chamado espera a API, mas deixa escrever', async () => {
    vi.mocked(comentarTicket).mockResolvedValue(comentario)
    const formulario = montar(true)

    await comentar(formulario, 'O erro voltou.')

    expect(comentarTicket).not.toHaveBeenCalled()
    expect(botao(formulario).disabled).toBe(true)
    expect(botao(formulario).textContent).toBe('Comentar')
    expect(campo(formulario).readOnly).toBe(false)
    expect(campo(formulario).value).toBe('O erro voltou.')

    await formulario.setProps({ acaoEmAndamento: false })
    await clicarEmComentar(formulario)

    expect(vi.mocked(comentarTicket).mock.calls).toEqual([[7, { texto: 'O erro voltou.' }]])
  })

  it.each([
    { caso: 'aceita', responder: (aceitar: () => void) => aceitar() },
    { caso: 'recusa', responder: (_aceitar: () => void, recusar: () => void) => recusar() },
  ])('avisa quando começa a esperar a API e quando ela $caso', async ({ responder }) => {
    let aceitar = () => {}
    let recusar = () => {}
    vi.mocked(comentarTicket).mockReturnValue(
      new Promise((resolve, reject) => {
        aceitar = () => resolve(comentario)
        recusar = () => reject({ isAxiosError: true })
      }),
    )
    const formulario = montar()

    await comentar(formulario, 'O erro voltou.')
    expect(formulario.emitted('update:enviando')).toEqual([[true]])

    responder(aceitar, recusar)
    await flushPromises()

    expect(formulario.emitted('update:enviando')).toEqual([[true], [false]])
  })
})
