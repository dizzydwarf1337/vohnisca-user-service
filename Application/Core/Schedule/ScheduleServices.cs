using Application.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Application.Core.Schedule;

public static class ScheduleServices
{
    public static IServiceCollection AddSchedule(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<CampaignChecks>();
        services.AddScoped<CampaignBook>();
        services.AddScoped<Herald>();
        services.AddScoped<IJobHandler, RemindJob>();
        services.AddScoped<IJobHandler, AskAgainJob>();
        services.AddScoped<IJobHandler, TallyJob>();
        services.AddScoped<IJobHandler, ExtendSeriesJob>();
        services.AddScoped<IJobHandler, PollEndsJob>();
        services.AddScoped<IJobHandler, SweepJob>();
        return services;
    }
}
