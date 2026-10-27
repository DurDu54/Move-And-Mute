FROM mcr.microsoft.com/dotnet/sdk:10.0.100 AS sdk
WORKDIR /src
COPY global.json ./global.json
COPY backend/ ./backend/
RUN dotnet restore backend/MoveAndMute.sln

FROM sdk AS api-publish
RUN dotnet publish backend/src/MoveAndMute.Api/MoveAndMute.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=api-publish /app/publish ./
RUN mkdir -p /app/uploads/puzzles && chown -R $APP_UID:$APP_UID /app/uploads
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MoveAndMute.Api.dll"]

FROM sdk AS migration-bundle
WORKDIR /src/backend
RUN dotnet tool restore
RUN mkdir -p /app && dotnet tool run dotnet-ef migrations bundle \
    --project src/MoveAndMute.Infrastructure \
    --startup-project src/MoveAndMute.Api \
    --configuration Release \
    --target-runtime linux-x64 \
    --output /app/migrate

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrator
WORKDIR /app
COPY --from=migration-bundle /app/migrate ./migrate
COPY --from=sdk /src/backend/src/MoveAndMute.Api/appsettings.json ./appsettings.json
USER $APP_UID
ENTRYPOINT ["/app/migrate"]
