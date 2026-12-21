import { onMounted, ref } from 'vue'

import { lerErroDeFormulario } from '@/api/erros'
import { consultarPainel } from '@/api/painel'
import type { PainelResponse } from '@/types/api'

export function usePainel() {
  const painel = ref<PainelResponse | null>(null)
  const carregando = ref(true)
  const mensagem = ref('')

  // Nada no endereço muda o que o painel mostra. Por isso basta buscar ao abrir a tela, sem um watch.
  onMounted(async () => {
    try {
      painel.value = await consultarPainel()
    } catch (erro) {
      mensagem.value = lerErroDeFormulario(erro).mensagem
    }

    carregando.value = false
  })

  return { painel, carregando, mensagem }
}
