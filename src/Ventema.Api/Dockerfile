FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Ventema.sln", "./"]
COPY ["src/Ventema.Domain/Ventema.Domain.csproj", "src/Ventema.Domain/"]
COPY ["src/Ventema.Application/Ventema.Application.csproj", "src/Ventema.Application/"]
COPY ["src/Ventema.Infrastructure/Ventema.Infrastructure.csproj", "src/Ventema.Infrastructure/"]
COPY ["src/Ventema.Api/Ventema.Api.csproj", "src/Ventema.Api/"]

RUN dotnet restore "src/Ventema.Api/Ventema.Api.csproj"

COPY ["src/", "src/"]
WORKDIR "/src/src/Ventema.Api"
RUN dotnet publish "Ventema.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Ventema.Api.dll"]
