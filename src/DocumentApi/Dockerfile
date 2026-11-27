FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY src/DocumentApi/DocumentApi.csproj src/DocumentApi/
RUN dotnet restore src/DocumentApi/DocumentApi.csproj

COPY src/DocumentApi/ src/DocumentApi/
WORKDIR /app/src/DocumentApi
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "DocumentApi.dll"]
