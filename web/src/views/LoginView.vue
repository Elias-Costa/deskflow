<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'

import { entrar } from '@/api/auth'
import { lerProblemDetails } from '@/api/erros'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const router = useRouter()
const sessao = useSessaoStore()

const email = ref('')
const senha = ref('')
const mensagem = ref('')
const errosPorCampo = ref<Record<string, string[]>>({})

async function enviar() {
  mensagem.value = ''
  errosPorCampo.value = {}

  // Só a chamada fica no try: uma falha ao guardar a sessão ou ao trocar de tela não é culpa da API.
  let acesso: AcessoResponse
  try {
    acesso = await entrar({ email: email.value, senha: senha.value })
  } catch (erro) {
    mostrarErro(erro)
    return
  }

  sessao.entrar(acesso)
  await router.push('/tickets')
}

function mostrarErro(erro: unknown) {
  const problema = lerProblemDetails(erro)

  if (problema?.errors) {
    errosPorCampo.value = problema.errors
    return
  }

  mensagem.value = problema?.detail ?? 'Não foi possível falar com o servidor. Tente de novo em instantes.'
}
</script>

<template>
  <main>
    <h1>Entrar</h1>

    <!-- Sem o novalidate, o navegador barraria o e-mail inválido com uma mensagem dele. Quem confere os dados é a API. -->
    <form novalidate @submit.prevent="enviar">
      <p v-if="mensagem" role="alert">{{ mensagem }}</p>

      <div>
        <label for="email">E-mail</label>
        <input id="email" v-model="email" type="email" />
        <span v-for="erro in errosPorCampo.email" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <div>
        <label for="senha">Senha</label>
        <input id="senha" v-model="senha" type="password" />
        <span v-for="erro in errosPorCampo.senha" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <button type="submit">Entrar</button>
    </form>
  </main>
</template>
