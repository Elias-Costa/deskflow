import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import { lerErroDeFormulario } from '@/api/erros'
import { consultarPainel } from '@/api/painel'
import { useSessaoStore } from '@/stores/sessao'
import type { PainelResponse } from '@/types/api'

export function usePainel() {
  const router = useRouter()
  const sessao = useSessaoStore()

  const painel = ref<PainelResponse | null>(null)
  const carregando = ref(true)
  const mensagem = ref('')

  const idDaPessoa = computed(() => sessao.acesso?.id)
  const ehAtendente = computed(() => sessao.ehAtendente)

  // Outra pessoa pode entrar em outra aba, e o painel não pode continuar na tela de quem não o pode ver (RF-09). O perfil entra
  // na conta porque a mesma pessoa pode voltar sem ser mais atendente. O immediate faz a primeira carga.
  watch(
    [idDaPessoa, ehAtendente],
    async (_atual, _anterior, aoSerSubstituida) => {
      // Quem saiu não é outra pessoa: a tela já está a caminho do login, e a chamada iria sem token.
      if (!sessao.estaAutenticado) {
        return
      }

      // A resposta pedida pela pessoa anterior pode chegar depois da troca.
      let substituida = false
      aoSerSubstituida(() => {
        substituida = true
      })

      carregando.value = true
      mensagem.value = ''

      // A guarda do router só age ao trocar de endereço, e aqui ele não mudou.
      if (!ehAtendente.value) {
        await router.replace('/tickets')
        return
      }

      let numeros: PainelResponse
      try {
        numeros = await consultarPainel()
      } catch (erro) {
        if (!substituida) {
          mensagem.value = lerErroDeFormulario(erro).mensagem
          carregando.value = false
        }
        return
      }

      if (substituida) {
        return
      }

      painel.value = numeros
      carregando.value = false
    },
    { immediate: true },
  )

  return { painel, carregando, mensagem }
}
