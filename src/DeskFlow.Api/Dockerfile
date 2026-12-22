# O contexto do build é a raiz do repositório: a API depende dos outros três projetos e do Directory.Build.props.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /codigo

# Só os arquivos de projeto antes do restore: enquanto eles não mudam, o Docker reaproveita os pacotes já baixados.
COPY Directory.Build.props .
COPY src/DeskFlow.Domain/DeskFlow.Domain.csproj src/DeskFlow.Domain/
COPY src/DeskFlow.Application/DeskFlow.Application.csproj src/DeskFlow.Application/
COPY src/DeskFlow.Infrastructure/DeskFlow.Infrastructure.csproj src/DeskFlow.Infrastructure/
COPY src/DeskFlow.Api/DeskFlow.Api.csproj src/DeskFlow.Api/
RUN dotnet restore src/DeskFlow.Api

COPY src/ src/
RUN dotnet publish src/DeskFlow.Api --no-restore --configuration Release --output /publicado

# Sem o SDK nem o código-fonte. Não é a Alpine porque ela vem sem o ICU, e o SqlClient não abre conexão sem ele.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publicado .

# O padrão da imagem é o root, e a API não precisa dele. O APP_UID é o usuário comum que a própria imagem já traz.
USER $APP_UID

ENTRYPOINT ["dotnet", "DeskFlow.Api.dll"]
