# Imagem do MeetingAgent.Web para publicação em container.
# Multi-stage: o SDK compila e publica; a imagem final carrega só o runtime ASP.NET.
# Contexto de build = raiz do repositório.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore isolado dos .csproj primeiro para aproveitar cache de camadas.
COPY MeetingAgent.Domain/MeetingAgent.Domain.csproj MeetingAgent.Domain/
COPY MeetingAgent.Application/MeetingAgent.Application.csproj MeetingAgent.Application/
COPY MeetingAgent.Infrastructure/MeetingAgent.Infrastructure.csproj MeetingAgent.Infrastructure/
COPY MeetingAgent.Web/MeetingAgent.Web.csproj MeetingAgent.Web/
RUN dotnet restore MeetingAgent.Web/MeetingAgent.Web.csproj

COPY MeetingAgent.Domain/ MeetingAgent.Domain/
COPY MeetingAgent.Application/ MeetingAgent.Application/
COPY MeetingAgent.Infrastructure/ MeetingAgent.Infrastructure/
COPY MeetingAgent.Web/ MeetingAgent.Web/
RUN dotnet publish MeetingAgent.Web/MeetingAgent.Web.csproj \
    -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# Escuta HTTP na 8080. Sem porta HTTPS configurada, UseHttpsRedirection apenas registra
# um aviso e não redireciona — o webhook do WAHA chega por HTTP interno.
# GC workstation reduz o consumo de memória em hosts pequenos.
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0

EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "MeetingAgent.Web.dll"]
