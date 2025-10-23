using Hangfire;
using System;

namespace HumHum.Backend.Services
{
    public class HangfireServiceActivator : JobActivator
    {
        private readonly IServiceProvider serviceProvider;

        public HangfireServiceActivator(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        public override object ActivateJob(Type jobType)
        {
            return serviceProvider.GetService(jobType);
        }
    }
}
