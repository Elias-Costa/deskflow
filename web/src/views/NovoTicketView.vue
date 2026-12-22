<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'

import { lerErroDeFormulario } from '@/api/erros'
import { abrirTicket } from '@/api/tickets'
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
    return
  }

  await router.push(`/tickets/${ticket.id}`)
}
</script>

<template>
  <main>
    <h1 tabindex="-1">Abrir chamado</h1>

    <form @submit.prevent="enviar">
      <p v-if="mensagem" role="alert">{{ mensagem }}</p>

      <div class="campo">
        <label for="titulo">Título</label>
        <input id="titulo" v-model="titulo" type="text" />
        <span v-for="erro in errosPorCampo.titulo" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <div class="campo">
        <label for="descricao">Descrição</label>
        <textarea id="descricao" v-model="descricao" rows="8"></textarea>
        <span v-for="erro in errosPorCampo.descricao" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <div class="campo">
        <label for="modulo">Módulo</label>
        <select id="modulo" v-model="modulo">
          <option :value="null">Selecione</option>
          <option v-for="(texto, valor) in textoDoModulo" :key="valor" :value="valor">{{ texto }}</option>
        </select>
        <span v-for="erro in errosPorCampo.modulo" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <div class="campo">
        <label for="prioridade">Prioridade</label>
        <select id="prioridade" v-model="prioridade">
          <option :value="null">Selecione</option>
          <option v-for="(texto, valor) in textoDaPrioridade" :key="valor" :value="valor">{{ texto }}</option>
        </select>
        <span v-for="erro in errosPorCampo.prioridade" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <!-- Desabilitado, ele também impede o envio pelo Enter. Sem isso, dois cliques seguidos abririam dois chamados. -->
      <button type="submit" class="principal" :disabled="enviando">Abrir chamado</button>
    </form>
  </main>
</template>

<style scoped>
/* A descrição pede mais largura que um formulário curto, mas uma linha da largura da tela toda seria difícil de ler. */
form {
  max-width: 40rem;
}
</style>
