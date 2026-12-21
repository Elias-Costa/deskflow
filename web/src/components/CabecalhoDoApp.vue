<script setup lang="ts">
import { useRouter } from 'vue-router'

import { useSessaoStore } from '@/stores/sessao'

const router = useRouter()
const sessao = useSessaoStore()

async function sair() {
  sessao.sair()
  await router.push('/login')
}
</script>

<template>
  <header v-if="sessao.acesso !== null">
    <span>{{ sessao.acesso.nome }}</span>
    <button type="button" @click="sair">Sair</button>
  </header>
</template>
