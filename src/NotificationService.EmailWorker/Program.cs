using Microsoft.EntityFrameworkCore;
using Serilog;
using NotificationService.Core.Interfaces;
using NotificationService.Infrastructure.Data;
using NotificationService.Infrastructure.Services.Messaging;
using NotificationService.Infrastructure.Services.Providers;

namespace NotificationService.EmailWorker;

public class Program
{
    public static void Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .WriteTo.File("logs/email-worker-.log", rollingInterval: RollingInterval.Day)
            .CreateLogger();

        try
        {
            Log.Information("Starting Email Worker");
            CreateHostBuilder(args).Build().Run();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Email Worker terminated unexpectedly");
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
                // Database Context
                services.AddDbContext<NotificationDbContext>(options =>
                    options.UseSqlServer(hostContext.Configuration.GetConnectionString("DefaultConnection")));

                // Message Queue
                services.AddSingleton<IMessageQueue>(sp =>
                {
                    var rabbitMqConnection = hostContext.Configuration.GetConnectionString("RabbitMQ") ?? "amqp://guest:guest@localhost:5672";
                    var logger = sp.GetRequiredService<ILogger<RabbitMQService>>();
                    return new RabbitMQService(rabbitMqConnection, logger);
                });

                // Email Provider
                services.AddScoped<INotificationProvider, SendGridEmailProvider>();

                // Worker Service
                services.AddHostedService<EmailWorker>();
            });
}
