<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink, useRouter } from 'vue-router'

import { cadastrar } from '@/api/auth'
import { lerErroDeFormulario } from '@/api/erros'
import CampoDoFormulario from '@/components/CampoDoFormulario.vue'
import { useFocoNoErro } from '@/composables/useFocoNoErro'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const router = useRouter()
const sessao = useSessaoStore()

const nome = ref('')
const email = ref('')
const senha = ref('')
const enviando = ref(false)
const mensagem = ref('')
const errosPorCampo = ref<Record<string, string[]>>({})

const { formulario, focarPrimeiroErro } = useFocoNoErro()

async function enviar() {
  enviando.value = true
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
    // Só o erro libera o botão. No sucesso, ele continua desabilitado até a tela trocar, porque a conta já existe.
    enviando.value = false
    await focarPrimeiroErro()
    return
  }

  sessao.entrar(acesso)
  await router.push('/tickets')
}
</script>

<template>
  <main class="tela-de-acesso">
    <!-- Não é título: o h1 é o da tela. Quem já entrou também pode abrir esta tela, e aí o nome já está no cabeçalho. -->
    <p v-if="!sessao.estaAutenticado" class="marca nome-do-sistema">DeskFlow</p>

    <div class="bloco">
      <h1 tabindex="-1">Cadastrar-se</h1>

      <!-- Sem o novalidate, o navegador barraria o e-mail inválido com uma mensagem dele. Quem confere os dados é a API. -->
      <form ref="formulario" novalidate @submit.prevent="enviar">
        <p v-if="mensagem" role="alert">{{ mensagem }}</p>

        <CampoDoFormulario id="nome" v-slot="{ atributos }" rotulo="Nome" :erros="errosPorCampo.nome">
          <input v-bind="atributos" v-model="nome" type="text" autocomplete="name" />
        </CampoDoFormulario>

        <CampoDoFormulario id="email" v-slot="{ atributos }" rotulo="E-mail" :erros="errosPorCampo.email">
          <input v-bind="atributos" v-model="email" type="email" autocomplete="email" />
        </CampoDoFormulario>

        <CampoDoFormulario id="senha" v-slot="{ atributos }" rotulo="Senha" dica="De 8 a 100 caracteres." :erros="errosPorCampo.senha">
          <input v-bind="atributos" v-model="senha" type="password" autocomplete="new-password" />
        </CampoDoFormulario>

        <!-- Desabilitado, ele também impede o envio pelo Enter. Sem isso, o segundo de dois cliques seguidos
             receberia o erro do e-mail que o primeiro acabou de cadastrar. -->
        <button type="submit" class="principal" :disabled="enviando">{{ enviando ? 'Cadastrando...' : 'Cadastrar' }}</button>
      </form>

      <p class="outra-tela">Já tem conta? <RouterLink to="/login">Entrar</RouterLink></p>
    </div>
  </main>
</template>
