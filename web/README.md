# Front do DeskFlow

As telas do DeskFlow, em Vue 3 com TypeScript. Precisa do Node 24.

## Rodar

```sh
npm ci
npm run dev
```

Abre em `http://localhost:5173` e fala com a API em `http://localhost:5280`, que precisa estar no ar. O endereço dela é a
variável `VITE_API_URL`, em `.env.development`.

## Conferir

```sh
npm run test:unit -- --run
npm run build
```

O `build` também confere os tipos.
