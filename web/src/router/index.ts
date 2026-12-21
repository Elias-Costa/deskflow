import { createRouter, createWebHistory } from 'vue-router'

import { useSessaoStore } from '@/stores/sessao'
import CadastroView from '@/views/CadastroView.vue'
import DetalheDoTicketView from '@/views/DetalheDoTicketView.vue'
import LoginView from '@/views/LoginView.vue'
import NovoTicketView from '@/views/NovoTicketView.vue'
import TicketsView from '@/views/TicketsView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    // Só as telas públicas levam marca: esquecê-la numa tela nova exige login a mais, em vez de deixá-la aberta.
    { path: '/login', component: LoginView, meta: { publica: true } },
    { path: '/cadastro', component: CadastroView, meta: { publica: true } },
    { path: '/tickets', component: TicketsView },
    { path: '/tickets/novo', component: NovoTicketView },
    {
      // Sem o \d+, /tickets/abc abriria o detalhe em vez de contar como endereço desconhecido.
      path: '/tickets/:id(\\d+)',
      component: DetalheDoTicketView,
      // O parâmetro do endereço é sempre texto, e a tela recebe o número já convertido.
      props: (rota) => ({ id: Number(rota.params.id) }),
    },
    { path: '/:caminho(.*)*', redirect: '/tickets' },
  ],
})

router.beforeEach((destino) => {
  // A store é pedida aqui, e não no topo do arquivo, porque ele é carregado antes de o Pinia ser instalado.
  const sessao = useSessaoStore()

  if (destino.meta.publica === true || sessao.estaAutenticado) {
    return true
  }

  return { path: '/login', query: { redirect: destino.fullPath } }
})

export default router
