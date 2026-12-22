FROM node:24-alpine AS build
WORKDIR /codigo

# Só os arquivos de pacote antes do npm ci: enquanto eles não mudam, o Docker reaproveita as dependências já baixadas.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .

# O Vite grava o endereço nos arquivos durante o build. Defini-lo só ao rodar o contêiner não teria efeito.
ARG VITE_API_URL
RUN npm run build

# Só o nginx e os arquivos prontos, sem o Node nem o código-fonte.
FROM nginx:stable-alpine
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /codigo/dist /usr/share/nginx/html
