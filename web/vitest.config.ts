import { fileURLToPath } from 'node:url'
import { mergeConfig, defineConfig, configDefaults } from 'vitest/config'
import viteConfig from './vite.config.ts'

export default mergeConfig(
  viteConfig,
  defineConfig({
    test: {
      environment: 'jsdom',
      exclude: [...configDefaults.exclude, 'e2e/**'],
      root: fileURLToPath(new URL('./', import.meta.url)),
      setupFiles: ['src/__tests__/substitutoDoDialog.ts'],
      // As datas saem no fuso da máquina. Sem um fuso fixo, o mesmo teste daria uma hora aqui e outra no CI, que roda em UTC.
      env: { TZ: 'America/Sao_Paulo' },
    },
  }),
)
