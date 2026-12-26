using Microsoft.AspNetCore.Mvc;
using WorkLens.Application.Work;
using WorkLens.Infrastructure.Email;
using WorkLens.Infrastructure.Work;

namespace WorkLens.Api.Work;

internal static class WorkServiceExtensions
{
    public static IServiceCollection AddDailyWork(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<WorkingDays>();
        services.AddScoped<IWorkLogService, WorkLogService>();
        services.AddScoped<IBlockerService, BlockerService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IPhotoService, PhotoService>();
        services.AddScoped<ILeaveService, LeaveService>();
        services.AddScoped<ITimesheetService, TimesheetService>();
        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IOverviewService, OverviewService>();
        services.AddScoped<IImportService, ImportService>();
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.Section));
        services.AddHostedService<NotificationMailer>();
        services.Configure<MvcOptions>(options => options.Filters.Add<FeatureGateFilter>());
        return services;
    }
}
