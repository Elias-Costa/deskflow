import type { Perfil } from '@/types/api'

// O Record exige um texto para cada valor: se o tipo ganhar um perfil novo, o type-check acusa aqui o que falta.
export const textoDoPerfil: Record<Perfil, string> = {
  Cliente: 'Cliente',
  Agente: 'Agente',
  Admin: 'Admin',
}
