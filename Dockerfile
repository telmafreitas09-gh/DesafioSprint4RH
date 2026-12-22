# Receita para rodar a API GestãoRH Pro em um container (usada pelo Render)

# Etapa 1: compila e publica o projeto com o SDK do .NET 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaura os pacotes primeiro (acelera as próximas compilações)
COPY DesafioSprint4RH/DesafioSprint4RH.csproj DesafioSprint4RH/
RUN dotnet restore DesafioSprint4RH/DesafioSprint4RH.csproj

# Copia o restante do código e publica a versão final
COPY DesafioSprint4RH/ DesafioSprint4RH/
RUN dotnet publish DesafioSprint4RH/DesafioSprint4RH.csproj -c Release -o /app/publish --no-restore

# Etapa 2: imagem leve, só com o necessário para rodar
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Pasta dos arquivos de atestado (com permissão para o usuário do container)
RUN mkdir -p /app/Uploads && chown -R $APP_UID /app/Uploads
USER $APP_UID

ENV ASPNETCORE_ENVIRONMENT=Production

# O Render informa a porta na variável PORT; sem ela, usa a 8080
EXPOSE 8080
CMD ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} exec dotnet DesafioSprint4RH.dll"]
