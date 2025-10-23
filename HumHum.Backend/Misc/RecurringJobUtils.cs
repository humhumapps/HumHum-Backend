using Hangfire;
using Microsoft.Extensions.Logging;
using System;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace HumHum.Backend.Misc
{
    public static class RecurringJobUtils
    {
        public static bool AddOrUpdateThenTrigger(string recurringJobId, Expression<Func<Task>> methodCall,
            string cronExpression, ILogger logger, TimeZoneInfo timeZone = null)
        {
            try
            {
                RecurringJob.AddOrUpdate(recurringJobId, methodCall, cronExpression, timeZone);

                RecurringJob.TriggerJob(recurringJobId);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.DispatchRecurringJob, ex, "Failed to dispatch recurring job with id {0}",
                    recurringJobId);
            }

            return false;
        }

        public static bool DeleteRecurringJob(string recurringJobId, ILogger logger)
        {
            try
            {
                RecurringJob.RemoveIfExists(recurringJobId);

                return true;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CancelRecurringJob, ex, "Failed to cancel recurring job with id {0}",
                    recurringJobId);
            }

            return false;
        }
    }
}
