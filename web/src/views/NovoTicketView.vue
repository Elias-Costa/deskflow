<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'

import { lerErroDeFormulario } from '@/api/erros'
import { abrirTicket } from '@/api/tickets'
import CampoDoFormulario from '@/components/CampoDoFormulario.vue'
import { useFocoNoErro } from '@/composables/useFocoNoErro'
import { textoDaPrioridade, textoDoModulo } from '@/textos/chamado'
import type { Modulo, Prioridade, TicketResponse } from '@/types/api'

const router = useRouter()

const titulo = ref('')
const descricao = ref('')
// Nulo enquanto a pessoa não escolhe. Um texto vazio não é nenhum dos valores da API: ela falharia ao ler o JSON e não diria o
// que falta nos outros campos.
const modulo = ref<Modulo | null>(null)
const prioridade = ref<Prioridade | null>(null)

const enviando = ref(false)
const mensagem = ref('')
const errosPorCampo = ref<Record<string, string[]>>({})

const { formulario, focarPrimeiroErro } = useFocoNoErro()

async function enviar() {
  enviando.value = true
  mensagem.value = ''
  errosPorCampo.value = {}

  // Só a chamada fica no try: uma falha ao trocar de tela não é culpa da API.
  let ticket: TicketResponse
  try {
    ticket = await abrirTicket({
      titulo: titulo.value,
      descricao: descricao.value,
      modulo: modulo.value,
      prioridade: prioridade.value,
    })
  } catch (erro) {
    const erroLido = lerErroDeFormulario(erro)
    mensagem.value = erroLido.mensagem
    errosPorCampo.value = erroLido.errosPorCampo
    // Só o erro libera o botão. No sucesso, ele continua desabilitado até a tela trocar, porque o chamado já existe.
    enviando.value = false
    await focarPrimeiroErro()
    return
  }

  await router.push(`/tickets/${ticket.id}`)
}
</script>

<template>
  <main>
    <h1 tabindex="-1">Abrir chamado</h1>

    <form ref="formulario" class="bloco" @submit.prevent="enviar">
      <p v-if="mensagem" role="alert">{{ mensagem }}</p>

      <CampoDoFormulario id="titulo" v-slot="{ atributos }" rotulo="Título" dica="De 5 a 120 caracteres." :erros="errosPorCampo.titulo">
        <input v-bind="atributos" v-model="titulo" type="text" />
      </CampoDoFormulario>

      <CampoDoFormulario id="descricao" v-slot="{ atributos }" rotulo="Descrição" :erros="errosPorCampo.descricao">
        <textarea v-bind="atributos" v-model="descricao" rows="8"></textarea>
      </CampoDoFormulario>

      <div class="lado-a-lado">
        <CampoDoFormulario id="modulo" v-slot="{ atributos }" rotulo="Módulo" :erros="errosPorCampo.modulo">
          <select v-bind="atributos" v-model="modulo">
            <option :value="null">Selecione</option>
            <option v-for="(texto, valor) in textoDoModulo" :key="valor" :value="valor">{{ texto }}</option>
          </select>
        </CampoDoFormulario>

        <CampoDoFormulario id="prioridade" v-slot="{ atributos }" rotulo="Prioridade" :erros="errosPorCampo.prioridade">
          <select v-bind="atributos" v-model="prioridade">
            <option :value="null">Selecione</option>
            <option v-for="(texto, valor) in textoDaPrioridade" :key="valor" :value="valor">{{ texto }}</option>
          </select>
        </CampoDoFormulario>
      </div>

      <!-- Desabilitado, ele também impede o envio pelo Enter. Sem isso, dois cliques seguidos abririam dois chamados. -->
      <button type="submit" class="principal" :disabled="enviando">{{ enviando ? 'Abrindo...' : 'Abrir chamado' }}</button>
    </form>
  </main>
</template>

<style scoped>
/* A descrição pede mais largura que um formulário curto, mas uma linha da largura da tela toda seria difícil de ler. */
main {
  max-width: 46rem;
}

.lado-a-lado {
  display: flex;
  flex-wrap: wrap;
  column-gap: var(--espaco-medio);
}

/* Os dois dividem a linha por igual e, quando não cabem com esta largura, a prioridade passa para a de baixo. */
.lado-a-lado .campo {
  flex: 1 1 14rem;
}
</style>
