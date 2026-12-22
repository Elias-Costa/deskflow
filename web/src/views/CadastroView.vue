<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'

import { cadastrar } from '@/api/auth'
import { lerErroDeFormulario } from '@/api/erros'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const router = useRouter()
const sessao = useSessaoStore()

const nome = ref('')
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
    acesso = await cadastrar({ nome: nome.value, email: email.value, senha: senha.value })
  } catch (erro) {
    const erroLido = lerErroDeFormulario(erro)
    mensagem.value = erroLido.mensagem
    errosPorCampo.value = erroLido.errosPorCampo
    return
  }

  sessao.entrar(acesso)
  await router.push('/tickets')
}
</script>

<template>
  <main class="tela-estreita">
    <h1 tabindex="-1">Cadastrar-se</h1>

    <!-- Sem o novalidate, o navegador barraria o e-mail inválido com uma mensagem dele. Quem confere os dados é a API. -->
    <form novalidate @submit.prevent="enviar">
      <p v-if="mensagem" role="alert">{{ mensagem }}</p>

      <div class="campo">
        <label for="nome">Nome</label>
        <input id="nome" v-model="nome" type="text" />
        <span v-for="erro in errosPorCampo.nome" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <div class="campo">
        <label for="email">E-mail</label>
        <input id="email" v-model="email" type="email" />
        <span v-for="erro in errosPorCampo.email" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <div class="campo">
        <label for="senha">Senha</label>
        <input id="senha" v-model="senha" type="password" />
        <span v-for="erro in errosPorCampo.senha" :key="erro" class="erro">{{ erro }}</span>
      </div>

      <button type="submit" class="principal">Cadastrar</button>
    </form>

    <p>Já tem conta? <RouterLink to="/login">Entrar</RouterLink></p>
  </main>
</template>
