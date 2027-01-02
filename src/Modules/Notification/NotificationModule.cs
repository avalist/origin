using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Features.CreateConsumerEmails;
using Origin.Modules.Notification.Features.CreateInvitationEmails;
using Origin.Modules.Notification.Features.CreateNotices;
using Origin.Modules.Notification.Features.CreateOwnerEmails;
using Origin.Modules.Notification.Features.SendEmail;
using Origin.Modules.Notification.Infrastructure;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Email.Smtp;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification;

public sealed class NotificationModule : IModule
{
    public Assembly Assembly => typeof(NotificationModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var services = builder.Services;
        services.AddModuleDbContext<NotificationDbContext>(builder.Configuration, NotificationDbContext.Schema);
        services.TryAddSingleton(TimeProvider.System);
        services.AddRecoverySettings();
        services.AddSingleton(new NoticeTemplates(NoticeTemplates.Current));

        services.AddScoped<OperatorNotices>();
        services.AddOutbox<NotificationDbContext>()
            .AddEventHandler<ActivityPaused, StageNoticeHandler, NotificationDbContext>("stage-notices")
            .AddEventHandler<ActivityReopened, StageNoticeHandler, NotificationDbContext>("stage-notices")
            .AddEventHandler<VerificationSubmitted, ReviewNoticeHandler, NotificationDbContext>("review-notices")
            .AddEventHandler<ChannelSubmitted, ReviewNoticeHandler, NotificationDbContext>("review-notices")
            .AddEventHandler<ListingSubmitted, ReviewNoticeHandler, NotificationDbContext>("review-notices")
            .AddEventHandler<CampaignSubmitted, ReviewNoticeHandler, NotificationDbContext>("review-notices")
            .AddEventHandler<CampaignOutdated, ReviewNoticeHandler, NotificationDbContext>("review-notices")
            .AddEventHandler<VerificationDecided, ReviewDecidedHandler, NotificationDbContext>("owner-emails")
            .AddEventHandler<ChannelDecided, ReviewDecidedHandler, NotificationDbContext>("owner-emails")
            .AddEventHandler<ListingDecided, ReviewDecidedHandler, NotificationDbContext>("owner-emails")
            .AddEventHandler<CampaignDecided, ReviewDecidedHandler, NotificationDbContext>("owner-emails")
            .AddEventHandler<EnforcementChanged, ReviewDecidedHandler, NotificationDbContext>("owner-emails")
            .AddEventHandler<BrandInactive, ReviewDecidedHandler, NotificationDbContext>("owner-emails")
            .AddEventHandler<InvitationIssued, InvitationIssuedHandler, NotificationDbContext>("invitation-emails")
            .AddEventHandler<ConsumerMailRequested, ConsumerMailRequestedHandler, NotificationDbContext>("consumer-emails")
            .AddEventHandler<EmailRequested, EmailRequestedHandler, NotificationDbContext>("send-email");
        services.AddScoped<IInvitationEmailStatus, InvitationEmailStatus>();

        services.AddMetrics().AddSingleton<EmailMetrics>();
        services.AddOptions<EmailOptions>().Bind(builder.Configuration.GetSection(EmailOptions.Section)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<EmailOptions>, EmailOptionsValidator>();
        services.AddSingleton<EmailProvider>();

        // Another provider is one more sender with its own name, options and folder.
        services.AddKeyedSingleton<IEmailSender, SmtpEmailSender>(SmtpOptions.Provider);
        services.AddOptions<SmtpOptions>().Bind(builder.Configuration.GetSection(SmtpOptions.Section)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<NotificationDbContext>(
            connectionString, NotificationDbContext.Schema, options => new NotificationDbContext(options), cancellationToken);
}
