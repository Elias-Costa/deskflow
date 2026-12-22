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
          <td data-nome="Perfil">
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
table {
  width: 100%;
  border-collapse: collapse;
  background: var(--cor-superficie);
}

th,
td {
  padding: var(--espaco-pequeno);
  border-bottom: 1px solid var(--cor-borda);
  text-align: left;
  vertical-align: top;
}

/* O nome e o e-mail podem ser compridos e sem nenhum espaço. Sem a quebra, eles alargariam a tela. */
.texto-livre {
  overflow-wrap: anywhere;
}

/* Abaixo desta largura, um e-mail comum seria partido no meio para caber ao lado do nome, e cada pessoa vira um bloco. */
@media (max-width: 40rem) {
  thead {
    display: none;
  }

  table,
  tbody,
  tr {
    display: block;
  }

  table {
    background: none;
  }

  tr {
    margin-bottom: var(--espaco-medio);
    padding: var(--espaco-pequeno);
    border: 1px solid var(--cor-borda);
    border-radius: var(--raio);
    background: var(--cor-superficie);
  }

  td {
    display: grid;
    grid-template-columns: 4rem 1fr;
    gap: var(--espaco-pequeno);
    padding: calc(var(--espaco-pequeno) / 2) 0;
    border-bottom: none;
  }

  td::before {
    content: attr(data-nome);
    font-weight: 600;
  }
}
</style>
