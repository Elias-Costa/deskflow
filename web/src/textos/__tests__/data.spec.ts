import { describe, expect, it } from 'vitest'

import { formatarData } from '@/textos/data'

// O vitest.config.ts fixa o fuso em America/Sao_Paulo, três horas atrás do UTC.
describe('data na tela', () => {
  it('mostra a data em UTC no horário local', () => {
    expect(formatarData('2026-12-21T17:30:00+00:00')).toBe('21/12/2026, 14:30')
  })

  it('mostra o dia anterior quando o horário local ainda não virou', () => {
    expect(formatarData('2026-12-22T01:30:00+00:00')).toBe('21/12/2026, 22:30')
  })
})
