import { createRouter, createWebHistory } from 'vue-router'

import { useSessaoStore } from '@/stores/sessao'
import CadastroView from '@/views/CadastroView.vue'
import DetalheDoTicketView from '@/views/DetalheDoTicketView.vue'
import LoginView from '@/views/LoginView.vue'
import NovoTicketView from '@/views/NovoTicketView.vue'
import PainelView from '@/views/PainelView.vue'
import TicketsView from '@/views/TicketsView.vue'
import UsuariosView from '@/views/UsuariosView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    // Quem leva a marca é a tela pública, e não a que exige login: esquecê-la numa tela nova pede login a mais, em vez de
    // deixá-la aberta.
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
    { path: '/painel', component: PainelView, meta: { soAtendente: true } },
    { path: '/usuarios', component: UsuariosView, meta: { soAdmin: true } },
    { path: '/:caminho(.*)*', redirect: '/tickets' },
  ],
})

router.beforeEach((destino) => {
  // A store é pedida aqui, e não no topo do arquivo, porque ele é carregado antes de o Pinia ser instalado.
  const sessao = useSessaoStore()

  if (destino.meta.publica === true) {
    return true
  }

  // Vem antes do perfil: sem sessão, ninguém é atendente, e quem é perderia a tela pedida em vez de entrar e voltar a ela.
  if (!sessao.estaAutenticado) {
    return { path: '/login', query: { redirect: destino.fullPath } }
  }

  // Evita só uma tela que a API recusaria. O perfil guardado no navegador pode ser editado, e quem protege os dados é ela.
  if (destino.meta.soAtendente === true && !sessao.ehAtendente) {
    return '/tickets'
  }

  if (destino.meta.soAdmin === true && !sessao.ehAdmin) {
    return '/tickets'
  }

  return true
})

export default router
