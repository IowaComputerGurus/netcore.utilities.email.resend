using ICG.NetCore.Utilities.Email;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace NetCore.Utilities.Email.Resend.IntegrationTest
{
    internal static class Program
    {
        static void Main(string[] args)
        {
            // Defaults to EmailDeliveryOptions:Mode = Capture (see appsettings.json) so no API key is required;
            // captured messages are written to .email-outbox. To send for real, set Mode to Live and supply
            // ResendServiceOptions:ResendApiKey via user secrets or environment variables.
            var host = Host.CreateDefaultBuilder(args)
                .ConfigureServices((context, services) =>
                {
                    // Register services
                    services.AddTransient<IMyService, MyService>();
                    services.UseIcgNetCoreUtilitiesEmailResend(context.Configuration);
                })
                .Build();

            // Resolve your service
            var myService = host.Services.GetRequiredService<IMyService>();
            myService.Run();
        }
    }

    // Service interface and implementation
    public interface IMyService
    {
        void Run();
    }

    public class MyService(IEmailService emailService, IEmailOutbox outbox) : IMyService
    {
        public void Run()
        {
            var result = emailService.SendMessageAsync("test@test.com", "Testing", "<p>Hello from Resend</p>").Result;
            Console.WriteLine($"Email sent result: {result}");
            foreach (var captured in outbox.ListAsync(5).Result)
                Console.WriteLine($"Captured: {captured.Subject} -> {string.Join(", ", captured.To.Select(t => t.Email))}");
        }
    }
}
