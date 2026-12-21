<script setup lang="ts">
import { onMounted, onUnmounted } from 'vue'
import { RouterView, useRoute, useRouter } from 'vue-router'

import CabecalhoDoApp from '@/components/CabecalhoDoApp.vue'
import { useSessaoStore } from '@/stores/sessao'

const rota = useRoute()
const router = useRouter()
const sessao = useSessaoStore()

async function acompanharOutraAba() {
  sessao.reler()

  // A guarda do router só age ao trocar de tela, e esta aba está parada numa que já não pode mostrar.
  if (!sessao.estaAutenticado && rota.meta.publica !== true) {
    await router.push({ path: '/login', query: { redirect: rota.fullPath } })
  }
}

// O navegador dispara o storage só nas outras abas, nunca na que mudou o localStorage. Por isso o Sair e o 401 desta aba não
// passam por aqui.
onMounted(() => window.addEventListener('storage', acompanharOutraAba))
onUnmounted(() => window.removeEventListener('storage', acompanharOutraAba))
</script>

<template>
  <CabecalhoDoApp />
  <RouterView />
</template>
