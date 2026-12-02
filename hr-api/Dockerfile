FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 5267

ENV ASPNETCORE_URLS=http://+:5267

USER app
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG configuration=Release
WORKDIR /src
COPY ["hr-api/hr-api.csproj", "hr-api/"]
RUN dotnet restore "hr-api/hr-api.csproj"
COPY . .
WORKDIR "/src/hr-api"
RUN dotnet build "hr-api.csproj" -c $configuration -o /app/build

FROM build AS publish
ARG configuration=Release
RUN dotnet publish "hr-api.csproj" -c $configuration -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "hr-api.dll"]
