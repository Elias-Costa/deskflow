<script setup lang="ts">
import { nextTick, ref, useTemplateRef } from 'vue'

import { lerErroDeFormulario } from '@/api/erros'
import { comentarTicket } from '@/api/tickets'
import CampoDoFormulario from '@/components/CampoDoFormulario.vue'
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
const aviso = ref('')
const errosPorCampo = ref<Record<string, string[]>>({})

const campo = useTemplateRef('campo')

// O botão fica desabilitado durante o envio, e com isso perde o foco. O campo é o único do formulário, e por isso serve ao sucesso e
// a qualquer erro. No erro, o leitor de tela só o lê junto com o campo depois que a tela muda.
async function devolverFoco() {
  await nextTick()
  campo.value?.focus()
}

async function enviar() {
  enviando.value = true
  mensagem.value = ''
  aviso.value = ''
  errosPorCampo.value = {}

  // Só a chamada fica no try: uma falha ao mostrar o comentário não é culpa da API.
  let comentario: ComentarioResponse
  try {
    comentario = await comentarTicket(props.ticketId, { texto: texto.value })
  } catch (erro) {
    const erroLido = lerErroDeFormulario(erro)
    mensagem.value = erroLido.mensagem
    errosPorCampo.value = erroLido.errosPorCampo
    await devolverFoco()
    return
  } finally {
    enviando.value = false
  }

  texto.value = ''
  aviso.value = 'Comentário adicionado.'
  // Se a pessoa já foi para outro chamado, este formulário saiu da tela, e o Vue ignora o aviso. É o que impede o comentário de
  // aparecer no chamado errado.
  emit('comentado', comentario)
  await devolverFoco()
}
</script>

<template>
  <form @submit.prevent="enviar">
    <p v-if="mensagem" role="alert">{{ mensagem }}</p>

    <CampoDoFormulario id="comentario" v-slot="{ atributos }" rotulo="Novo comentário" :erros="errosPorCampo.texto">
      <!-- Só leitura durante o envio: o que fosse digitado até a resposta sumiria quando o sucesso esvaziasse o campo. -->
      <textarea ref="campo" v-bind="atributos" v-model="texto" rows="4" :readonly="enviando"></textarea>
    </CampoDoFormulario>

    <!-- Sem o disabled, dois cliques seguidos repetiriam o comentário, que não pode ser apagado (RN-06). Durante uma ação, a nova
         busca dela trocaria o chamado na tela no meio do envio, e o comentário sumiria ou apareceria duas vezes. -->
    <button type="submit" :disabled="enviando || acaoEmAndamento">{{ enviando ? 'Comentando...' : 'Comentar' }}</button>
    <!-- Fica na página mesmo vazio: o leitor de tela só anuncia com segurança o texto que muda num elemento que já existia. -->
    <p role="status">{{ aviso }}</p>
  </form>
</template>

<style scoped>
form {
  margin-top: var(--espaco-largo);
}

.campo {
  margin-bottom: 0.75rem;
}

[role='status'] {
  margin: var(--espaco-pequeno) 0 0;
  color: var(--cor-texto-secundario);
  font-size: var(--texto-pequeno);
}

[role='status']:empty {
  margin: 0;
}
</style>
