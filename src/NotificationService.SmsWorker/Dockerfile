FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/NotificationService.SmsWorker/NotificationService.SmsWorker.csproj", "src/NotificationService.SmsWorker/"]
COPY ["src/NotificationService.Application/NotificationService.Application.csproj", "src/NotificationService.Application/"]
COPY ["src/NotificationService.Infrastructure/NotificationService.Infrastructure.csproj", "src/NotificationService.Infrastructure/"]
COPY ["src/NotificationService.Core/NotificationService.Core.csproj", "src/NotificationService.Core/"]
RUN dotnet restore "src/NotificationService.SmsWorker/NotificationService.SmsWorker.csproj"
COPY . .
WORKDIR "/src/src/NotificationService.SmsWorker"
RUN dotnet build "NotificationService.SmsWorker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "NotificationService.SmsWorker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "NotificationService.SmsWorker.dll"]
