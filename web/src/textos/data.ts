// Sem timeZone, o Intl usa o fuso do navegador, que é o de quem está lendo.
const formatoDeData = new Intl.DateTimeFormat('pt-BR', { dateStyle: 'short', timeStyle: 'short' })

export function formatarData(dataEmUtc: string): string {
  return formatoDeData.format(new Date(dataEmUtc))
}
