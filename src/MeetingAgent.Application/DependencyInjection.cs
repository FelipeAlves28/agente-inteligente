using MeetingAgent.Application.Abstractions;
using MeetingAgent.Application.Calendar;
using MeetingAgent.Application.Common.Options;
using MeetingAgent.Application.Common.Time;
using MeetingAgent.Application.Conversations;
using MeetingAgent.Application.Meetings;
using MeetingAgent.Application.Notifications;
using MeetingAgent.Application.Risk;
using MeetingAgent.Application.Scheduling;
using MeetingAgent.Application.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAgent.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AgentOptions>(configuration.GetSection(AgentOptions.SectionName));
        services.Configure<UserAdminOptions>(configuration.GetSection(UserAdminOptions.SectionName));

        services.AddSingleton<IPasswordGenerator, TemporaryPasswordGenerator>();
        services.AddScoped<IBusinessCalendar, BusinessCalendar>();

        services.AddScoped<IMeetingAppService, MeetingAppService>();
        services.AddScoped<ICalendarSyncService, CalendarSyncService>();
        services.AddScoped<IMeetingCalendarRefresher, MeetingCalendarRefresher>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IConfirmationDispatchService, ConfirmationDispatchService>();
        services.AddScoped<IReminderDispatchService, ReminderDispatchService>();
        services.AddScoped<INoResponseDispatchService, NoResponseDispatchService>();

        services.AddScoped<INoShowRiskAssessor, NoShowRiskService>();
        services.AddScoped<ISlotSuggestionService, SlotSuggestionService>();
        services.AddScoped<IRescheduleChoiceInterpreter, RescheduleChoiceInterpreter>();
        services.AddScoped<IRescheduleRequestParser, KeywordRescheduleRequestParser>();
        services.AddScoped<IMeetingReschedulingService, MeetingReschedulingService>();
        services.AddScoped<IMeetingConfirmationService, MeetingConfirmationService>();
        services.AddScoped<IConversationFlowService, ConversationFlowService>();
        services.AddScoped<INotificationAppService, NotificationAppService>();

        return services;
    }
}
