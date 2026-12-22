<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import { entrar } from '@/api/auth'
import { lerErroDeFormulario } from '@/api/erros'
import CampoDoFormulario from '@/components/CampoDoFormulario.vue'
import { useFocoNoErro } from '@/composables/useFocoNoErro'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const rota = useRoute()
const router = useRouter()
const sessao = useSessaoStore()

const email = ref('')
const senha = ref('')
const enviando = ref(false)
const mensagem = ref('')
const errosPorCampo = ref<Record<string, string[]>>({})

const { formulario, focarPrimeiroErro } = useFocoNoErro()

function telaDepoisDeEntrar(): string {
  // Vem da URL, que qualquer pessoa pode montar: é texto, lista quando o parâmetro se repete, ou nulo quando vem sem valor.
  const redirect = rota.query.redirect

  // Com duas barras no começo, o navegador entende o endereço de outro site.
  if (typeof redirect === 'string' && redirect.startsWith('/') && !redirect.startsWith('//')) {
    return redirect
  }

  return '/tickets'
}

async function enviar() {
  enviando.value = true
  mensagem.value = ''
  errosPorCampo.value = {}

  // Só a chamada fica no try: uma falha ao guardar a sessão ou ao trocar de tela não é culpa da API.
  let acesso: AcessoResponse
  try {
    acesso = await entrar({ email: email.value, senha: senha.value })
  } catch (erro) {
    const erroLido = lerErroDeFormulario(erro)
    mensagem.value = erroLido.mensagem
    errosPorCampo.value = erroLido.errosPorCampo
    // Só o erro libera o botão. No sucesso, ele continua desabilitado até a tela trocar, porque a pessoa já entrou.
    enviando.value = false
    await focarPrimeiroErro()
    return
  }

  sessao.entrar(acesso)
  await router.push(telaDepoisDeEntrar())
}
</script>

<template>
  <main class="tela-de-acesso">
    <!-- Não é título: o h1 é o da tela. Quem já entrou também pode abrir esta tela, e aí o nome já está no cabeçalho. -->
    <p v-if="!sessao.estaAutenticado" class="marca nome-do-sistema">DeskFlow</p>

    <div class="bloco">
      <h1 tabindex="-1">Entrar</h1>

      <!-- Sem o novalidate, o navegador barraria o e-mail inválido com uma mensagem dele. Quem confere os dados é a API. -->
      <form ref="formulario" novalidate @submit.prevent="enviar">
        <p v-if="mensagem" role="alert">{{ mensagem }}</p>

        <CampoDoFormulario id="email" v-slot="{ atributos }" rotulo="E-mail" :erros="errosPorCampo.email">
          <input v-bind="atributos" v-model="email" type="email" autocomplete="username" />
        </CampoDoFormulario>

        <CampoDoFormulario id="senha" v-slot="{ atributos }" rotulo="Senha" :erros="errosPorCampo.senha">
          <input v-bind="atributos" v-model="senha" type="password" autocomplete="current-password" />
        </CampoDoFormulario>

        <!-- Desabilitado, ele também impede o envio pelo Enter. Sem isso, dois cliques seguidos fariam dois logins. -->
        <button type="submit" class="principal" :disabled="enviando">{{ enviando ? 'Entrando...' : 'Entrar' }}</button>
      </form>

      <p class="outra-tela">Não tem conta? <RouterLink to="/cadastro">Cadastrar-se</RouterLink></p>
    </div>
  </main>
</template>
