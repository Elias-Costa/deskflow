import { createRouter, createWebHistory } from 'vue-router'

import CadastroView from '@/views/CadastroView.vue'
import LoginView from '@/views/LoginView.vue'
import TicketsView from '@/views/TicketsView.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/login', component: LoginView },
    { path: '/cadastro', component: CadastroView },
    { path: '/tickets', component: TicketsView },
  ],
})

export default router
