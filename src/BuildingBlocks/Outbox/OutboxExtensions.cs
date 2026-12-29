using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Stages;

namespace Origin.BuildingBlocks.Outbox;

public static class OutboxExtensions
{
    public const string ActivitySourceName = "Origin.Outbox";

    /// <summary>
    /// Maps the table of events that this module publishes, and audit records, because replaying an event writes one
    /// in the same transaction. The context needs snake case names.
    /// </summary>
    public static ModelBuilder MapOutbox(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.MapAuditAppend().Entity<OutboxMessage>(message =>
        {
            message.ToTable("outbox_messages");
            message.Property(row => row.Id).ValueGeneratedNever();
            message.Property(row => row.Type).HasMaxLength(128);
            message.Property(row => row.Payload).HasColumnType("jsonb");
            message.Property(row => row.RecoveryPeriod).HasMaxLength(RecoverySettings.MaxLength);
            message.Property(row => row.TraceParent).HasMaxLength(64);
            // Due at once by the database clock, which the worker compares it with.
            message.Property(row => row.NextAttemptAt).HasDefaultValueSql("now()");
            message.Property(row => row.ErrorCode).HasMaxLength(200);
            message.HasIndex(row => row.NextAttemptAt).HasDatabaseName("ix_outbox_messages_waiting")
                .HasFilter("processed_at IS NULL AND failed_at IS NULL");
        });
        return modelBuilder;
    }

    /// <summary>Maps the receipts of the events that this module handles.</summary>
    public static ModelBuilder MapHandlerReceipts(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.Entity<HandlerReceipt>(receipt =>
        {
            receipt.ToTable("handler_receipts");
            receipt.HasKey(row => new { row.EventId, row.Handler });
            receipt.Property(row => row.Handler).HasMaxLength(128);
            receipt.Property(row => row.HandledAt).HasDefaultValueSql("now()");
        });
        return modelBuilder;
    }

    /// <summary>Adds an event to the context. It is saved, or not, together with the caller's other changes.</summary>
    public static void AppendEvent<TEvent>(
        this DbContext context, TEvent integrationEvent, RecoverySettings recovery, TimeProvider time, DateTimeOffset? notBefore = null)
        where TEvent : IIntegrationEvent
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(recovery);
        ArgumentNullException.ThrowIfNull(time);
        context.Add(OutboxMessage.From(integrationEvent, recovery.Period, time.GetUtcNow(), notBefore));
    }

    /// <summary>Tells the worker to deliver the events in this module's outbox.</summary>
    public static IServiceCollection AddOutbox<TContext>(this IServiceCollection services) where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.AddSingleton(new OutboxSource(typeof(TContext)));
    }

    /// <summary>Lets operators list and replay the failed work of every registered outbox.</summary>
    public static IServiceCollection AddOutboxAdministration(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddRecoverySettings();
        services.TryAddScoped<IOutboxAdministration, OutboxAdministration>();
        return services;
    }

    /// <summary>
    /// Registers a handler whose changes and receipts are saved in <typeparamref name="TContext"/>. The name is
    /// stored in receipts, so never change it.
    /// </summary>
    public static IServiceCollection AddEventHandler<TEvent, THandler, TContext>(this IServiceCollection services, string name)
        where TEvent : IIntegrationEvent
        where THandler : class, IEventHandler<TEvent>
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        services.TryAddScoped<THandler>();
        return services.AddSingleton<HandlerRegistration>(new HandlerRegistration<TEvent, THandler>(name, typeof(TContext)));
    }

    /// <summary>
    /// Runs the handlers of every registered outbox. Only the worker calls this: the API registers the same modules
    /// but must do no background work.
    /// </summary>
    public static IServiceCollection AddOutboxDispatcher(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddRecoverySettings();
        services.AddOptions<OutboxOptions>().Bind(configuration.GetSection(OutboxOptions.Section)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<OutboxOptions>, OutboxOptionsValidator>();
        services.AddSingleton<HandlerRegistry>();
        services.AddSingleton<EventProcessor>();
        services.AddSingleton<DispatcherHealth>();
        services.AddMetrics().AddSingleton<OutboxMetrics>();
        services.AddHealthChecks().AddCheck<DispatcherHealth>("outbox");
        return services.AddHostedService<OutboxDispatcher>();
    }

    /// <summary>The module's name for operators and metrics, which is its schema.</summary>
    internal static string OutboxModule(this DbContext context) => context.OutboxTable().GetSchema()!;

    internal static IEntityType OutboxTable(this DbContext context) => context.Model.FindEntityType(typeof(OutboxMessage))
        ?? throw new InvalidOperationException($"{context.GetType().Name} has no outbox. Call MapOutbox and add a migration.");

    private sealed class OutboxOptionsValidator(HandlerRegistry handlers) : IValidateOptions<OutboxOptions>
    {
        public ValidateOptionsResult Validate(string? name, OutboxOptions options) =>
            options.Problem(handlers.MostForOneEvent) is { } problem
                ? ValidateOptionsResult.Fail($"{OutboxOptions.Section}: {problem}")
                : ValidateOptionsResult.Success;
    }
}
