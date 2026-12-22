<script setup lang="ts">
import { computed } from 'vue'

const props = defineProps<{
  id: string
  rotulo: string
  dica?: string
  erros?: string[]
}>()

const idDaDica = computed(() => `${props.id}-dica`)

function idDoErro(indice: number): string {
  return `${props.id}-erro-${indice}`
}

// O campo em si vem de quem usa este componente, porque pode ser input, textarea ou select. Aqui ficam só os atributos que o
// ligam à dica e aos erros, para que o leitor de tela os leia junto com o rótulo (RNF-26).
const atributos = computed(() => {
  const erros = props.erros ?? []
  const idsDaDescricao = erros.map((_erro, indice) => idDoErro(indice))
  if (props.dica) {
    idsDaDescricao.unshift(idDaDica.value)
  }

  return {
    id: props.id,
    // Com undefined, o Vue não escreve o atributo.
    'aria-invalid': erros.length > 0 ? true : undefined,
    'aria-describedby': idsDaDescricao.length > 0 ? idsDaDescricao.join(' ') : undefined,
  }
})
</script>

<template>
  <div class="campo">
    <label :for="id">{{ rotulo }}</label>
    <span v-if="dica" :id="idDaDica" class="dica">{{ dica }}</span>
    <slot :atributos="atributos" />
    <span v-for="(erro, indice) in erros" :id="idDoErro(indice)" :key="erro" class="erro">{{ erro }}</span>
  </div>
</template>
