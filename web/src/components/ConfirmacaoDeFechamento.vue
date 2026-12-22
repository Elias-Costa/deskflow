<script setup lang="ts">
import { onMounted, useTemplateRef } from 'vue'

const emit = defineEmits<{
  confirmar: []
  fechada: []
}>()

const janela = useTemplateRef('janela')

// Só o showModal prende o foco na janela, a fecha com Esc e devolve o foco ao botão de antes. O atributo open não faz nada disso.
onMounted(() => {
  janela.value?.showModal()
})

function confirmar() {
  janela.value?.close()
  emit('confirmar')
}
</script>

<template>
  <!-- O evento close vem dos dois botões e também do Esc. Por isso, é ele que avisa que a janela pode sair da tela. -->
  <dialog
    ref="janela"
    aria-labelledby="titulo-da-confirmacao"
    aria-describedby="aviso-da-confirmacao"
    @close="emit('fechada')"
  >
    <h2 id="titulo-da-confirmacao">Fechar o chamado?</h2>
    <p id="aviso-da-confirmacao">Depois de fechado, ele não poderá ser reaberto.</p>
    <div class="botoes">
      <!-- O foco começa aqui para que um Enter a mais não feche o chamado. -->
      <button type="button" autofocus @click="janela?.close()">Cancelar</button>
      <button type="button" @click="confirmar">Fechar chamado</button>
    </div>
  </dialog>
</template>

<style scoped>
dialog {
  width: min(26rem, calc(100% - 2 * var(--espaco-medio)));
  padding: var(--espaco-largo);
  border: none;
  border-radius: var(--raio-do-bloco);
  background: var(--cor-superficie);
  box-shadow: 0 1rem 3rem rgb(24 32 43 / 20%);
  color: var(--cor-texto);
}

dialog::backdrop {
  background: rgb(24 32 43 / 40%);
}

h2 {
  margin: 0 0 var(--espaco-pequeno);
  font-size: var(--texto-secao);
  line-height: 1.25;
}

p {
  margin: 0 0 var(--espaco-largo);
  color: var(--cor-texto-secundario);
}

.botoes {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: var(--espaco-pequeno);
}
</style>
