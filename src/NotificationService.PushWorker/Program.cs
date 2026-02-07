using Microsoft.EntityFrameworkCore;
using Serilog;
using NotificationService.Core.Interfaces;
using NotificationService.Infrastructure.Data;
using NotificationService.Infrastructure.Services.Messaging;
using NotificationService.Infrastructure.Services.Providers;

namespace NotificationService.PushWorker;

public class Program
{
    public static void Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File("logs/push-worker-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        try
        {
            Log.Information("Starting Push Worker");
            CreateHostBuilder(args).Build().Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Push Worker terminated unexpectedly");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseSerilog()
            .ConfigureServices((hostContext, services) =>
            {
                services.AddDbContext<NotificationDbContext>(options =>
                    options.UseSqlServer(hostContext.Configuration.GetConnectionString("DefaultConnection")));

                services.AddSingleton<IMessageQueue>(sp =>
                {
                    var rabbitMqConnection = hostContext.Configuration.GetConnectionString("RabbitMQ") ?? "amqp://guest:guest@localhost:5672";
                    var logger = sp.GetRequiredService<ILogger<RabbitMQService>>();
                    return new RabbitMQService(rabbitMqConnection, logger);
                });

                services.AddScoped<INotificationProvider, FirebasePushProvider>();
                services.AddHostedService<PushWorker>();
            });
}
