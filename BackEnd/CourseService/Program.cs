using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using CourseService.Repositories;
using CourseService.Security;

namespace CourseService
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var host = new HostBuilder()
                .ConfigureFunctionsWorkerDefaults()
                .ConfigureServices(services =>
                {
                    services.AddApplicationInsightsTelemetryWorkerService();
                    services.ConfigureFunctionsApplicationInsights();
                    services.AddSingleton<ICourseRepository, CosmosCourseRepository>();
                    services.AddSingleton<ITokenValidator, EntraTokenValidator>();
                })
                .Build();

            host.Run();
        }
    }
}