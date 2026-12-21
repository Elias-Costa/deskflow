import axios, { isAxiosError } from 'axios'

// O router importa as telas, e elas importam este arquivo. O ciclo funciona porque aqui o router só é usado dentro do
// interceptor, quando todos os arquivos já foram carregados.
import router from '@/router'
import { useSessaoStore } from '@/stores/sessao'

export const http = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
})

function autorizacao(token: string): string {
  return `Bearer ${token}`
}

function recusouOToken(erro: unknown, token: string): boolean {
  return (
    isAxiosError(erro) &&
    erro.response?.status === 401 &&
    // Nas rotas de acesso, o 401 é senha errada, mesmo quando a requisição leva o token de uma sessão guardada.
    !erro.config?.url?.startsWith('/api/auth/') &&
    erro.config?.headers.get('Authorization') === autorizacao(token)
  )
}

http.interceptors.request.use((config) => {
  // A store é pedida aqui, e não no topo do arquivo, porque ele é carregado antes de o Pinia ser instalado.
  const sessao = useSessaoStore()

  if (sessao.acesso !== null) {
    config.headers.set('Authorization', autorizacao(sessao.acesso.token))
  }

  return config
})

http.interceptors.response.use(undefined, async (erro: unknown) => {
  const sessao = useSessaoStore()

  // Quando várias chamadas da mesma tela são recusadas, só a primeira ainda encontra a sessão. As outras já veriam o login
  // como a tela atual.
  if (sessao.acesso !== null && recusouOToken(erro, sessao.acesso.token)) {
    sessao.sair()
    await router.push({ path: '/login', query: { redirect: router.currentRoute.value.fullPath } })
  }

  throw erro
})
