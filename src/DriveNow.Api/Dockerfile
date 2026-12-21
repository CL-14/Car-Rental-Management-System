# Build from the repository root: docker build -f src/DriveNow.Api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/DriveNow.Api/DriveNow.Api.csproj src/DriveNow.Api/
RUN dotnet restore src/DriveNow.Api
COPY src/DriveNow.Api src/DriveNow.Api
RUN dotnet publish src/DriveNow.Api -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The database lives in a volume the non-root user can write to
RUN mkdir /data && chown $APP_UID /data
VOLUME /data
ENV ConnectionStrings__Default="Data Source=/data/drivenow.db"
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "DriveNow.Api.dll"]
