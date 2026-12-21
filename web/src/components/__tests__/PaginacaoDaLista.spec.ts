import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'

import PaginacaoDaLista from '@/components/PaginacaoDaLista.vue'

function montar(pagina: number, totalPaginas: number) {
  const paginacao = mount(PaginacaoDaLista, { props: { pagina, totalPaginas } })
  const [anterior, proxima] = paginacao.findAll('button')

  return { paginacao, anterior: anterior!, proxima: proxima! }
}

describe('paginação da lista', () => {
  it.each([
    { caso: 'na primeira página', pagina: 1, totalPaginas: 3, semAnterior: true, semProxima: false },
    { caso: 'numa página do meio', pagina: 2, totalPaginas: 3, semAnterior: false, semProxima: false },
    { caso: 'na última página', pagina: 3, totalPaginas: 3, semAnterior: false, semProxima: true },
    { caso: 'com uma página só', pagina: 1, totalPaginas: 1, semAnterior: true, semProxima: true },
    { caso: 'sem nenhuma página', pagina: 1, totalPaginas: 0, semAnterior: true, semProxima: true },
  ])('só deixa ir aonde há página, $caso', ({ pagina, totalPaginas, semAnterior, semProxima }) => {
    const { anterior, proxima } = montar(pagina, totalPaginas)

    expect(anterior.text()).toBe('Anterior')
    expect(anterior.element.disabled).toBe(semAnterior)
    expect(proxima.text()).toBe('Próxima')
    expect(proxima.element.disabled).toBe(semProxima)
  })

  it('mostra a página atual e o total de páginas', () => {
    const { paginacao } = montar(2, 3)

    expect(paginacao.text()).toContain('Página 2 de 3')
  })

  it('pede a página vizinha ao clicar', async () => {
    const { paginacao, anterior, proxima } = montar(2, 3)

    await anterior.trigger('click')
    await proxima.trigger('click')

    expect(paginacao.emitted('mudar')).toEqual([[1], [3]])
  })
})
