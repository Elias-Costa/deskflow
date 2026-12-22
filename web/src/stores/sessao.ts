import { computed, ref } from 'vue'
import { defineStore } from 'pinia'

import type { AcessoResponse } from '@/types/api'

const CHAVE = 'deskflow.sessao'

function lerAcessoGuardado(): AcessoResponse | null {
  const guardado = localStorage.getItem(CHAVE)
  if (guardado === null) {
    return null
  }

  try {
    return JSON.parse(guardado) as AcessoResponse
  } catch {
    // Qualquer pessoa pode editar o localStorage. Um valor estragado só pede um novo login, em vez
    // de impedir o front de abrir.
    return null
  }
}

export const useSessaoStore = defineStore('sessao', () => {
  const acesso = ref<AcessoResponse | null>(lerAcessoGuardado())

  // Diz só que há uma sessão guardada. Se o token ainda vale, quem sabe é a API.
  const estaAutenticado = computed(() => acesso.value !== null)

  // Os dois só decidem o que a tela mostra. O perfil guardado no navegador pode ser editado, e quem protege os dados é a API
  // (RN-07).
  const ehAtendente = computed(() => acesso.value?.perfil === 'Agente' || acesso.value?.perfil === 'Admin')
  const ehAdmin = computed(() => acesso.value?.perfil === 'Admin')

  function entrar(novoAcesso: AcessoResponse) {
    localStorage.setItem(CHAVE, JSON.stringify(novoAcesso))
    acesso.value = novoAcesso
  }

  function sair() {
    localStorage.removeItem(CHAVE)
    acesso.value = null
  }

  // Outra aba do navegador pode ter entrado ou saído, e a store só leria isso ao recarregar a página.
  function reler() {
    acesso.value = lerAcessoGuardado()
  }

  return { acesso, estaAutenticado, ehAtendente, ehAdmin, entrar, sair, reler }
})
