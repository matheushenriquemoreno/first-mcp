# syntax=docker/dockerfile:1

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/EstoqueMoveis.Domain/EstoqueMoveis.Domain.csproj src/EstoqueMoveis.Domain/
COPY src/EstoqueMoveis.Application/EstoqueMoveis.Application.csproj src/EstoqueMoveis.Application/
COPY src/EstoqueMoveis.Infrastructure/EstoqueMoveis.Infrastructure.csproj src/EstoqueMoveis.Infrastructure/
COPY src/EstoqueMoveis.McpServer/EstoqueMoveis.McpServer.csproj src/EstoqueMoveis.McpServer/

RUN dotnet restore src/EstoqueMoveis.McpServer/EstoqueMoveis.McpServer.csproj

COPY src/ src/

RUN dotnet publish src/EstoqueMoveis.McpServer/EstoqueMoveis.McpServer.csproj \
    --configuration Release \
    --no-restore \
    --output /app

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Sem Estoque__Mongo__ConnectionString o servidor usa o repositório em memória.
# A plataforma de hospedagem só precisa definir PORT (padrão: 8080).
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    PORT=8080

COPY --from=build /app ./

USER app

EXPOSE 8080

ENTRYPOINT ["dotnet", "EstoqueMoveis.McpServer.dll", "--http"]
