<script setup lang="ts">
import { computed, ref } from 'vue'

import ConfirmacaoDeFechamento from '@/components/ConfirmacaoDeFechamento.vue'
import { useSessaoStore } from '@/stores/sessao'
import type { PessoaResponse, StatusTicket } from '@/types/api'

interface MudancaDeStatus {
  texto: string
  novoStatus: StatusTicket
  principal?: boolean
}

// As ações do RF-07, menos assumir, que depende também de quem é o responsável. Retomar e reabrir pedem o mesmo status, e por
// isso o texto do botão não pode sair do nome dele. O Record exige uma linha para cada status, mesmo a que não tem ação.
// A principal é a que costuma levar o chamado adiante. Ela é marcada aqui, e não pelo texto, porque Fechar só é a principal no
// Resolvido: no Aberto, é Assumir.
const mudancasPorStatus: Record<StatusTicket, MudancaDeStatus[]> = {
  Aberto: [{ texto: 'Fechar', novoStatus: 'Fechado' }],
  EmAtendimento: [
    { texto: 'Aguardar cliente', novoStatus: 'AguardandoCliente' },
    { texto: 'Resolver', novoStatus: 'Resolvido', principal: true },
  ],
  AguardandoCliente: [
    { texto: 'Retomar atendimento', novoStatus: 'EmAtendimento', principal: true },
    { texto: 'Resolver', novoStatus: 'Resolvido' },
  ],
  Resolvido: [
    { texto: 'Reabrir', novoStatus: 'EmAtendimento' },
    { texto: 'Fechar', novoStatus: 'Fechado', principal: true },
  ],
  Fechado: [],
}

const props = defineProps<{
  status: StatusTicket
  responsavel: PessoaResponse | null
  executando: boolean
}>()

const emit = defineEmits<{
  assumir: []
  mudarStatus: [novoStatus: StatusTicket]
}>()

const sessao = useSessaoStore()

// Compara o Id porque duas pessoas podem ter o mesmo nome.
const podeAssumirDeOutraPessoa = computed(
  () =>
    (props.status === 'EmAtendimento' || props.status === 'AguardandoCliente') &&
    props.responsavel?.id !== sessao.acesso?.id,
)

const confirmandoFechamento = ref(false)

// Só o fechamento pede confirmação, porque é o único que não tem volta (RN-03).
function pedirMudanca(novoStatus: StatusTicket) {
  if (novoStatus === 'Fechado') {
    confirmandoFechamento.value = true
  } else {
    emit('mudarStatus', novoStatus)
  }
}
</script>

<template>
  <!-- Esconder as ações não protege o chamado: quem recusa o cliente e a mudança proibida é a API. -->
  <div v-if="sessao.ehAtendente && status !== 'Fechado'" class="acoes" role="group" aria-label="Ações">
    <button
      v-if="status === 'Aberto'"
      type="button"
      class="principal"
      :disabled="executando"
      @click="emit('assumir')"
    >
      Assumir
    </button>
    <button v-if="podeAssumirDeOutraPessoa" type="button" :disabled="executando" @click="emit('assumir')">
      Assumir para mim
    </button>
    <button
      v-for="mudanca in mudancasPorStatus[status]"
      :key="mudanca.novoStatus"
      type="button"
      :class="{ principal: mudanca.principal }"
      :disabled="executando"
      @click="pedirMudanca(mudanca.novoStatus)"
    >
      {{ mudanca.texto }}
    </button>
    <ConfirmacaoDeFechamento
      v-if="confirmandoFechamento"
      @confirmar="emit('mudarStatus', 'Fechado')"
      @fechada="confirmandoFechamento = false"
    />
  </div>
</template>

<style scoped>
/* Os botões dividem a linha por igual. Sem o wrap, três ações lado a lado alargariam a tela estreita. */
.acoes {
  display: flex;
  flex-wrap: wrap;
  gap: var(--espaco-pequeno);
}

.acoes > button {
  flex: 1 1 auto;
}
</style>
