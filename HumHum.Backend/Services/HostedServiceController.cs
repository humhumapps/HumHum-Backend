using Microsoft.Extensions.Hosting;
using System.Threading;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class HostedServiceController<TService> : IHostedService where TService : IHostedService
    {
        private readonly IHostedService hostedService;

        public HostedServiceController(TService hostedService)
        {
            this.hostedService = hostedService;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            return hostedService.StartAsync(cancellationToken);
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return hostedService.StopAsync(cancellationToken);
        }
    }
}
