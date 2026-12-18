FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY contracts ./contracts
COPY src/InventoryService ./src/InventoryService
RUN dotnet restore src/InventoryService/InventoryService.csproj
RUN dotnet publish src/InventoryService/InventoryService.csproj -c Release -o /app/publish --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "InventoryService.dll"]
