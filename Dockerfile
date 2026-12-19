# Stage 1: Frontend (Vite) Build
FROM node:20-alpine AS frontend-build
WORKDIR /src/PhotoTagger/ClientApp
COPY PhotoTagger/ClientApp/package.json PhotoTagger/ClientApp/package-lock.json ./
RUN npm ci
COPY PhotoTagger/ClientApp/ ./
RUN npm run build

# Stage 2: Backend (.NET 8) Build & Publish
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS backend-build
WORKDIR /src
COPY PhotoTagger/PhotoTagger.csproj PhotoTagger/
RUN dotnet restore PhotoTagger/PhotoTagger.csproj
COPY PhotoTagger/ PhotoTagger/
COPY --from=frontend-build /src/PhotoTagger/wwwroot PhotoTagger/wwwroot
RUN dotnet publish PhotoTagger/PhotoTagger.csproj -c Release -o /app/publish --no-restore

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=backend-build /app/publish ./
RUN mkdir -p /app/wwwroot/uploads

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "PhotoTagger.dll"]