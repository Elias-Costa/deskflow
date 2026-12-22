<script setup lang="ts">
import { nextTick, onMounted, onUnmounted } from 'vue'
import { RouterView, START_LOCATION, useRoute, useRouter } from 'vue-router'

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

// A página não recarrega ao trocar de tela, e o leitor de tela só percebe a troca se o foco for para ela.
const pararDeAcompanharAsTelas = router.afterEach(async (destino, origem, falha) => {
  // Na primeira tela, quem lê a página é o próprio navegador. E mudar só o filtro ou a página da lista não troca de tela: o foco
  // continua no campo ou no botão em uso.
  if (falha || origem === START_LOCATION || destino.path === origem.path) {
    return
  }

  // A tela nova só está no HTML depois da próxima atualização.
  await nextTick()

  // O detalhe ainda não tem o h1 enquanto espera o chamado. Até lá, o foco fica no main.
  const alvo = document.querySelector<HTMLElement>('main h1') ?? document.querySelector<HTMLElement>('main')
  alvo?.focus()
})
onUnmounted(pararDeAcompanharAsTelas)
</script>

<template>
  <CabecalhoDoApp />
  <RouterView />
</template>
