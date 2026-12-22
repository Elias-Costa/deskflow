<script setup lang="ts">
import { ref } from 'vue'

import { lerErroDeFormulario } from '@/api/erros'
import { alterarPerfilDoUsuario } from '@/api/usuarios'
import { textoDoPerfil } from '@/textos/usuario'
import type { Perfil, UsuarioResponse } from '@/types/api'

const props = defineProps<{
  usuario: UsuarioResponse
}>()

const emit = defineEmits<{
  alterado: [perfil: Perfil]
}>()

// Uma cópia, para que um engano no seletor não mude a permissão de ninguém: o perfil só muda ao salvar.
const escolhido = ref<Perfil>(props.usuario.perfil)
const salvando = ref(false)
const mensagem = ref('')
const aviso = ref('')

async function salvar() {
  salvando.value = true
  mensagem.value = ''
  aviso.value = ''

  try {
    await alterarPerfilDoUsuario(props.usuario.id, { perfil: escolhido.value })
  } catch (erro) {
    mensagem.value = lerErroDeFormulario(erro).mensagem
    // O seletor é o único lugar da linha que diz o perfil. Com a escolha recusada nele, ela pareceria gravada.
    escolhido.value = props.usuario.perfil
    return
  } finally {
    salvando.value = false
  }

  // O perfil vai dentro do token, e o que a pessoa já tem não muda (RF-11).
  aviso.value = `Perfil alterado para ${textoDoPerfil[escolhido.value]}. Vale a partir do próximo login de ${props.usuario.nome}.`
  emit('alterado', escolhido.value)
}
</script>

<template>
  <form @submit.prevent="salvar">
    <div class="controles compacto">
      <!-- O nome vai no rótulo porque há um seletor e um botão por linha, e sem ele o leitor de tela os leria todos iguais. -->
      <select v-model="escolhido" :aria-label="`Perfil de ${usuario.nome}`" :disabled="salvando">
        <option v-for="(texto, valor) in textoDoPerfil" :key="valor" :value="valor">{{ texto }}</option>
      </select>
      <button type="submit" :aria-label="`Salvar o perfil de ${usuario.nome}`" :disabled="salvando">Salvar</button>
    </div>

    <p v-if="mensagem" role="alert">{{ mensagem }}</p>
    <!-- Fica na página mesmo vazio: o leitor de tela só anuncia com segurança o texto que muda num elemento que já existia. -->
    <p role="status">{{ aviso }}</p>
  </form>
</template>

<style scoped>
.controles {
  display: flex;
  flex-wrap: wrap;
  gap: var(--espaco-pequeno);
}

/* O nome da pessoa vai no aviso e pode ser comprido e sem nenhum espaço. */
p {
  margin: 0;
  overflow-wrap: anywhere;
}

p:not(:empty) {
  margin-top: var(--espaco-pequeno);
}
</style>
