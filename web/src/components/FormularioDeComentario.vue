<script setup lang="ts">
import { ref } from 'vue'

import { lerErroDeFormulario } from '@/api/erros'
import { comentarTicket } from '@/api/tickets'
import type { ComentarioResponse } from '@/types/api'

const props = defineProps<{
  ticketId: number
  acaoEmAndamento?: boolean
}>()

const emit = defineEmits<{
  comentado: [comentario: ComentarioResponse]
}>()

// A tela do chamado acompanha o envio, para desabilitar as ações enquanto ele espera a API. Sem quem acompanhe, o valor fica só
// aqui.
const enviando = defineModel<boolean>('enviando', { default: false })

const texto = ref('')
const mensagem = ref('')
const errosPorCampo = ref<Record<string, string[]>>({})

async function enviar() {
  enviando.value = true
  mensagem.value = ''
  errosPorCampo.value = {}

  // Só a chamada fica no try: uma falha ao mostrar o comentário não é culpa da API.
  let comentario: ComentarioResponse
  try {
    comentario = await comentarTicket(props.ticketId, { texto: texto.value })
  } catch (erro) {
    const erroLido = lerErroDeFormulario(erro)
    mensagem.value = erroLido.mensagem
    errosPorCampo.value = erroLido.errosPorCampo
    return
  } finally {
    enviando.value = false
  }

  texto.value = ''
  // Se a pessoa já foi para outro chamado, este formulário saiu da tela, e o Vue ignora o aviso. É o que impede o comentário de
  // aparecer no chamado errado.
  emit('comentado', comentario)
}
</script>

<template>
  <form @submit.prevent="enviar">
    <p v-if="mensagem" role="alert">{{ mensagem }}</p>

    <div class="campo">
      <label for="comentario">Novo comentário</label>
      <!-- Só leitura durante o envio: o que fosse digitado até a resposta sumiria quando o sucesso esvaziasse o campo. -->
      <textarea id="comentario" v-model="texto" rows="4" :readonly="enviando"></textarea>
      <span v-for="erro in errosPorCampo.texto" :key="erro" class="erro">{{ erro }}</span>
    </div>

    <!-- Sem o disabled, dois cliques seguidos repetiriam o comentário, que não pode ser apagado (RN-06). Durante uma ação, a nova
         busca dela trocaria o chamado na tela no meio do envio, e o comentário sumiria ou apareceria duas vezes. -->
    <button type="submit" :disabled="enviando || acaoEmAndamento">Comentar</button>
  </form>
</template>

<style scoped>
form {
  margin-top: var(--espaco-medio);
}
</style>
