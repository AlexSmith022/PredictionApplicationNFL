FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY NFLPredictions.csproj .
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM build AS migrations
RUN dotnet tool install dotnet-ef --version 9.0.11 --tool-path /tools
ENTRYPOINT ["/tools/dotnet-ef", "database", "update"]

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

ENTRYPOINT ["dotnet", "NFLPredictions.dll"]