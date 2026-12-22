import { nextTick, ref } from 'vue'

// Quem usa põe ref="formulario" no <form>, e o Vue guarda o elemento aqui.
export function useFocoNoErro() {
  const formulario = ref<HTMLFormElement | null>(null)

  async function focarPrimeiroErro() {
    // O campo só fica marcado como inválido no HTML depois da próxima atualização da tela.
    await nextTick()

    // O querySelector segue a ordem do HTML, que é a da tela. A dos erros na resposta da API pode ser outra.
    formulario.value?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus()
  }

  return { formulario, focarPrimeiroErro }
}
