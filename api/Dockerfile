FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY JobConnect.Api.sln ./
COPY src/JobConnect.Api/ ./src/JobConnect.Api/
RUN dotnet restore JobConnect.Api.sln
RUN dotnet publish src/JobConnect.Api/JobConnect.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish ./
ENV ASPNETCORE_URLS=http://+:8081
EXPOSE 8081
ENTRYPOINT ["dotnet", "JobConnect.Api.dll"]
