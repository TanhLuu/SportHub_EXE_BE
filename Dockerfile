# Base image for runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# SDK image for building the application
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files and restore dependencies to cache layer
COPY ["BidaPlatform_BE.sln", "./"]
COPY ["src/BidaPlatform.Presentation/BidaPlatform.Presentation.csproj", "src/BidaPlatform.Presentation/"]
COPY ["src/BidaPlatform.Application/BidaPlatform.Application.csproj", "src/BidaPlatform.Application/"]
COPY ["src/BidaPlatform.Domain/BidaPlatform.Domain.csproj", "src/BidaPlatform.Domain/"]
COPY ["src/BidaPlatform.Infrastructure/BidaPlatform.Infrastructure.csproj", "src/BidaPlatform.Infrastructure/"]

RUN dotnet restore

# Copy all source files and build
COPY . .
WORKDIR "/src/src/BidaPlatform.Presentation"
RUN dotnet build -c $BUILD_CONFIGURATION -o /app/build

# Publish the application
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final stage/image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "BidaPlatform.Presentation.dll"]
