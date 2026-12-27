FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Oficina.Domain/Oficina.Domain.csproj src/Oficina.Domain/
COPY src/Oficina.Application/Oficina.Application.csproj src/Oficina.Application/
COPY src/Oficina.Infrastructure/Oficina.Infrastructure.csproj src/Oficina.Infrastructure/
COPY src/Oficina.Api/Oficina.Api.csproj src/Oficina.Api/
RUN dotnet restore src/Oficina.Api/Oficina.Api.csproj
COPY src/ src/
RUN dotnet publish src/Oficina.Api/Oficina.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# UID numérico, para o Kubernetes conseguir verificar o runAsNonRoot.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Oficina.Api.dll"]
