FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["Directory.Packages.props", "./"]
COPY [".editorconfig", "./"]

COPY ["src/Rentura.Api/Rentura.Api.csproj", "src/Rentura.Api/"]
COPY ["src/Rentura.Application/Rentura.Application.csproj", "src/Rentura.Application/"]
COPY ["src/Rentura.Domain/Rentura.Domain.csproj", "src/Rentura.Domain/"]
COPY ["src/Rentura.Infrastructure/Rentura.Infrastructure.csproj", "src/Rentura.Infrastructure/"]
COPY ["src/Rentura.Persistence/Rentura.Persistence.csproj", "src/Rentura.Persistence/"]
COPY ["src/Rentura.SharedKernel/Rentura.SharedKernel.csproj", "src/Rentura.SharedKernel/"]

RUN dotnet restore "src/Rentura.Api/Rentura.Api.csproj"

COPY ["src/", "src/"]

WORKDIR "/src/src/Rentura.Api"
RUN dotnet publish "Rentura.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "Rentura.Api.dll"]
