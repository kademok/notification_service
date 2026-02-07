FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/NotificationService.EmailWorker/NotificationService.EmailWorker.csproj", "src/NotificationService.EmailWorker/"]
COPY ["src/NotificationService.Application/NotificationService.Application.csproj", "src/NotificationService.Application/"]
COPY ["src/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj", "src/NotificationService.Infrastructure/"]
COPY ["src/NotificationService.Core/NotificationService.Core.csproj", "src/NotificationService.Core/"]
RUN dotnet restore "src/NotificationService.EmailWorker/NotificationService.EmailWorker.csproj"
COPY . .
WORKDIR "/src/src/NotificationService.EmailWorker"
RUN dotnet build "NotificationService.EmailWorker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "NotificationService.EmailWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "NotificationService.EmailWorker.dll"]
