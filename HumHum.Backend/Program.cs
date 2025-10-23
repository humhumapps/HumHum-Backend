using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace HumHum.Backend
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                    webBuilder.ConfigureKestrel((kestrelOptions) =>
                    {
                        kestrelOptions.ConfigureEndpointDefaults(endpointsDefaults => endpointsDefaults.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1);
                    });
                });
    }
}
