<script setup lang="ts">
import { ref } from 'vue'
import { RouterLink, useRoute, useRouter } from 'vue-router'

import { entrar } from '@/api/auth'
import { lerErroDeFormulario } from '@/api/erros'
import { useSessaoStore } from '@/stores/sessao'
import type { AcessoResponse } from '@/types/api'

const rota = useRoute()
const router = useRouter()
const sessao = useSessaoStore()

const email = ref('')
const senha = ref('')
const mensagem = ref('')
const errosPorCampo = ref<Record<string, string[]>>({})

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
    return
  }

  sessao.entrar(acesso)
  await router.push(telaDepoisDeEntrar())
}
</script>

<template>
  <main class="tela-estreita">
    <h1 tabindex="-1">Entrar</h1>

    <!-- Sem o novalidate, o navegador barraria o e-mail inválido com uma mensagem dele. Quem confere os dados é a API. -->
    <form novalidate @submit.prevent="enviar">
      <p v-if="mensagem" role="alert">{{ mensagem }}</p>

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

      <button type="submit" class="principal">Entrar</button>
    </form>

    <p>Não tem conta? <RouterLink to="/cadastro">Cadastrar-se</RouterLink></p>
  </main>
</template>
