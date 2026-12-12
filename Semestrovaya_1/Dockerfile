FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /source
COPY . .
RUN dotnet restore src/Catan.csproj
COPY src/ src/
RUN dotnet publish src/Catan.csproj -c Release -o /app --no-restore
FROM mcr.microsoft.com/dotnet/runtime:9.0
WORKDIR /app
COPY --from=build /app/ ./
COPY sql/ ./sql/
ENV CATAN_URL=http://+:8080/
EXPOSE 8080
RUN mkdir -p /app/logs && chown -R ${APP_UID}:${APP_UID} /app/logs
USER $APP_UID
ENTRYPOINT ["dotnet", "Catan.dll"]
