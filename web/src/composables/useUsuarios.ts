import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'

import { lerErroDeFormulario } from '@/api/erros'
import { listarUsuarios } from '@/api/usuarios'
import { useSessaoStore } from '@/stores/sessao'
import type { Perfil, UsuarioResponse } from '@/types/api'

export function useUsuarios() {
  const router = useRouter()
  const sessao = useSessaoStore()

  const usuarios = ref<UsuarioResponse[]>([])
  const carregando = ref(true)
  const mensagem = ref('')

  const idDaPessoa = computed(() => sessao.acesso?.id)
  const ehAdmin = computed(() => sessao.ehAdmin)

  // Outra pessoa pode entrar em outra aba, e os e-mails não podem continuar na tela de quem não os pode ver (RF-11). O perfil
  // entra na conta porque a mesma pessoa pode voltar sem ser mais admin. O immediate faz a primeira carga.
  watch(
    [idDaPessoa, ehAdmin],
    async (_atual, _anterior, aoSerSubstituida) => {
      // Quem saiu não é outra pessoa: a tela já está a caminho do login, e a chamada iria sem token.
      if (!sessao.estaAutenticado) {
        return
      }

      // A resposta pedida pela pessoa anterior pode chegar depois da troca.
      let substituida = false
      aoSerSubstituida(() => {
        substituida = true
      })

      carregando.value = true
      mensagem.value = ''
      usuarios.value = []

      // A guarda do router só age ao trocar de endereço, e aqui ele não mudou.
      if (!ehAdmin.value) {
        await router.replace('/tickets')
        return
      }

      let lista: UsuarioResponse[]
      try {
        lista = await listarUsuarios()
      } catch (erro) {
        if (!substituida) {
          mensagem.value = lerErroDeFormulario(erro).mensagem
          carregando.value = false
        }
        return
      }

      if (substituida) {
        return
      }

      usuarios.value = lista
      carregando.value = false
    },
    { immediate: true },
  )

  // A API responde sem corpo, e a linha já sabe o perfil que salvou. Por isso não é preciso buscar a lista de novo.
  function trocarPerfil(id: string, perfil: Perfil) {
    const usuario = usuarios.value.find((pessoa) => pessoa.id === id)
    if (usuario) {
      usuario.perfil = perfil
    }
  }

  return { usuarios, carregando, mensagem, trocarPerfil }
}
