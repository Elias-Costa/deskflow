import { computed, ref, watch } from 'vue'

import { ehConflito, ehNaoEncontrado, ehRegraViolada, lerErroDeFormulario } from '@/api/erros'
import { alterarStatusDoTicket, assumirTicket, detalharTicket } from '@/api/tickets'
import { useSessaoStore } from '@/stores/sessao'
import type { ComentarioResponse, StatusTicket, TicketResponse } from '@/types/api'

export function useDetalheDoTicket(id: () => number) {
  const sessao = useSessaoStore()

  const ticket = ref<TicketResponse | null>(null)
  const carregando = ref(true)
  const mensagem = ref('')
  const executandoAcao = ref(false)
  // Separada da mensagem de cima, que toma o lugar do chamado: a recusa de uma ação aparece junto com ele.
  const mensagemDaAcao = ref('')
  // Quem preenche é o formulário. Uma ação e um comentário não esperam a API ao mesmo tempo: a nova busca da ação troca o chamado
  // inteiro, e o comentário que chegasse no meio dela sumiria da tela ou apareceria duas vezes (RF-08).
  const enviandoComentario = ref(false)

  const idDaPessoa = computed(() => sessao.acesso?.id)
  const perfil = computed(() => sessao.acesso?.perfil)

  // De um chamado para outro, só o número do endereço muda, e o Vue Router mantém a mesma tela montada. Por isso a carga
  // acompanha o número. Acompanha também a pessoa: outra pode entrar em outra aba, e talvez ela não possa ver este chamado
  // (RN-07). O perfil entra na conta porque a mesma pessoa pode voltar sem ser mais atendente. O immediate faz a primeira, que o
  // watch sozinho não faria.
  watch(
    [id, idDaPessoa, perfil],
    async ([idPedido], _anteriores, aoSerSubstituida) => {
      // Quem saiu não é outra pessoa: a tela já está a caminho do login, e a chamada iria sem token.
      if (!sessao.estaAutenticado) {
        return
      }

      // A resposta de um pedido antigo pode chegar depois da do novo e pôr na tela o chamado de outro endereço ou de outra pessoa.
      let substituida = false
      aoSerSubstituida(() => {
        substituida = true
      })

      carregando.value = true
      mensagem.value = ''
      // O que era de uma ação ou de um comentário do chamado ou da pessoa anterior não vale para esta carga. O formulário dele sai
      // da tela, e o fim do envio não chegaria aqui.
      executandoAcao.value = false
      mensagemDaAcao.value = ''
      enviandoComentario.value = false

      let detalhe: TicketResponse
      try {
        detalhe = await detalharTicket(idPedido)
      } catch (erro) {
        if (!substituida) {
          // Nem todo 404 traz a explicação da API: a rota dela não aceita um número grande demais, e o erro sai sem detail.
          mensagem.value = ehNaoEncontrado(erro) ? 'Chamado não encontrado.' : lerErroDeFormulario(erro).mensagem
          carregando.value = false
        }
        return
      }

      if (substituida) {
        return
      }

      ticket.value = detalhe
      carregando.value = false
    },
    { immediate: true },
  )

  // O comentário mais novo é sempre o último, como na ordem da API. Por isso não é preciso buscar o chamado de novo.
  function adicionarComentario(comentario: ComentarioResponse) {
    ticket.value?.comentarios.push(comentario)
  }

  async function executarAcao(acao: (idDoTicket: number) => Promise<void>) {
    const idDaAcao = id()
    const pessoaDaAcao = idDaPessoa.value
    const perfilDaAcao = perfil.value
    // Enquanto a API responde, a pessoa pode ir a outro chamado, sair ou voltar com outro perfil, e outra pode entrar em outra aba.
    const telaMudou = () =>
      id() !== idDaAcao || idDaPessoa.value !== pessoaDaAcao || perfil.value !== perfilDaAcao

    executandoAcao.value = true
    mensagemDaAcao.value = ''

    let mensagemNova = ''
    let precisaBuscar = true
    try {
      await acao(idDaAcao)
    } catch (erro) {
      mensagemNova = lerErroDeFormulario(erro).mensagem
      // Nos dois casos, outra pessoa mudou o chamado, e a tela ainda oferece as ações do status antigo: no 422, antes do pedido, e
      // no 409, ao mesmo tempo (RNF-10).
      precisaBuscar = ehRegraViolada(erro) || ehConflito(erro)
    }

    // A nova busca iria com o token de outra pessoa, ou sem nenhum, ou repetiria a que a troca de perfil já fez.
    if (telaMudou()) {
      return
    }

    // Busca sem passar pelo carregando, que tiraria o chamado da tela e, com ele, um comentário começado.
    let detalhe: TicketResponse | null = null
    if (precisaBuscar) {
      try {
        detalhe = await detalharTicket(idDaAcao)
      } catch {
        // Depois de uma recusa, é ela que a pessoa precisa ler. Depois do sucesso, só dizer que o servidor não respondeu faria
        // parecer que a mudança não foi feita.
        if (mensagemNova === '') {
          mensagemNova = 'A mudança foi feita, mas não foi possível atualizar a tela. Recarregue a página.'
        }
      }
    }

    // A mudança também pode acontecer durante a nova busca.
    if (telaMudou()) {
      return
    }

    if (detalhe !== null) {
      ticket.value = detalhe
    }
    mensagemDaAcao.value = mensagemNova
    // Só agora os botões voltam: antes da nova busca, eles ainda eram os do status antigo.
    executandoAcao.value = false
  }

  async function assumir() {
    await executarAcao(assumirTicket)
  }

  async function mudarStatus(novoStatus: StatusTicket) {
    await executarAcao((idDoTicket) => alterarStatusDoTicket(idDoTicket, { status: novoStatus }))
  }

  return {
    ticket,
    carregando,
    mensagem,
    executandoAcao,
    mensagemDaAcao,
    enviandoComentario,
    adicionarComentario,
    assumir,
    mudarStatus,
  }
}
