import axios from 'axios'

import { useSessaoStore } from '@/stores/sessao'

export const http = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
})

http.interceptors.request.use((config) => {
  // A store é pedida aqui, e não no topo do arquivo, porque ele é carregado antes de o Pinia ser instalado.
  const sessao = useSessaoStore()

  if (sessao.acesso !== null) {
    config.headers.set('Authorization', `Bearer ${sessao.acesso.token}`)
  }

  return config
})
