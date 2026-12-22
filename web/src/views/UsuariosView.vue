<script setup lang="ts">
import PerfilDoUsuario from '@/components/PerfilDoUsuario.vue'
import { useUsuarios } from '@/composables/useUsuarios'
import { useSessaoStore } from '@/stores/sessao'
import { textoDoPerfil } from '@/textos/usuario'

const sessao = useSessaoStore()
const { usuarios, carregando, mensagem, trocarPerfil } = useUsuarios()
</script>

<template>
  <main>
    <h1 tabindex="-1">Usuários</h1>

    <p v-if="carregando">Carregando usuários...</p>
    <p v-else-if="mensagem" role="alert">{{ mensagem }}</p>

    <!-- Não há aviso de lista vazia: quem abre a tela é um usuário e está sempre nela. -->
    <table v-else>
      <thead>
        <tr>
          <th scope="col">Nome</th>
          <th scope="col">E-mail</th>
          <th scope="col">Perfil</th>
        </tr>
      </thead>
      <tbody>
        <!-- O data-nome repete o nome da coluna porque, em tela estreita, o cabeçalho some e o CSS mostra o nome em cada dado. -->
        <tr v-for="usuario in usuarios" :key="usuario.id">
          <td data-nome="Nome" class="texto-livre">{{ usuario.nome }}</td>
          <td data-nome="E-mail" class="texto-livre">{{ usuario.email }}</td>
          <td data-nome="Perfil" class="perfil">
            <!-- Ninguém altera o próprio perfil (RN-09). Compara o Id porque duas pessoas podem ter o mesmo nome. -->
            <template v-if="usuario.id === sessao.acesso?.id">{{ textoDoPerfil[usuario.perfil] }}</template>
            <PerfilDoUsuario v-else :usuario="usuario" @alterado="(perfil) => trocarPerfil(usuario.id, perfil)" />
          </td>
        </tr>
      </tbody>
    </table>
  </main>
</template>

<style scoped>
/* O seletor é mais alto que o texto. Pela linha de base, o nome e o e-mail ficam na altura do que está escrito nele. */
td {
  vertical-align: baseline;
  /* Estas duas só valem nos blocos da tela estreita. Os nomes das colunas são curtos, e o seletor e o botão precisam do espaço. */
  grid-template-columns: 4rem 1fr;
  align-items: baseline;
}

/* Sem o mínimo, um nome comprido na tabela encolheria a coluna, e o botão cairia para baixo do seletor em todas as linhas. */
.perfil {
  min-width: 13rem;
}
</style>
