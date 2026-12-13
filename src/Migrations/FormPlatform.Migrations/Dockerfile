# Build context must be the repository root:
#   docker build -f src/Migrations/FormPlatform.Migrations/Dockerfile .
#
# The aspnet base image is required (not the smaller runtime image) because the
# module Infrastructure projects pull in the Microsoft.AspNetCore.App framework.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish src/Migrations/FormPlatform.Migrations/FormPlatform.Migrations.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "FormPlatform.Migrations.dll"]
