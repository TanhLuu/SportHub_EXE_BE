FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /repo
COPY src/BidaPlatform.Domain/*.csproj src/BidaPlatform.Domain/
COPY src/BidaPlatform.Application/*.csproj src/BidaPlatform.Application/
COPY src/BidaPlatform.Infrastructure/*.csproj src/BidaPlatform.Infrastructure/
COPY src/BidaPlatform.Presentation/*.csproj src/BidaPlatform.Presentation/
RUN dotnet restore src/BidaPlatform.Presentation/BidaPlatform.Presentation.csproj
COPY src/ src/
RUN dotnet publish src/BidaPlatform.Presentation/BidaPlatform.Presentation.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "BidaPlatform.Presentation.dll"]
