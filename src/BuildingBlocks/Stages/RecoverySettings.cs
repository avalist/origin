using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Origin.BuildingBlocks.Stages;

public enum RecoveryHold
{
    /// <summary>A setting is missing or not valid. It holds everything, like <see cref="On"/>.</summary>
    Invalid,
    On,
    ExceptCaseAccess,
    Off
}

/// <summary>
/// Where this process runs and whether real activity must wait after a restore. It comes from configuration and
/// never from the database, so restoring a database cannot change it.
/// </summary>
public sealed record RecoverySettings
{
    public const string EnvironmentKey = "Operations:Environment";
    public const string HoldKey = "Operations:RecoveryHold";
    public const string PeriodKey = "Operations:RecoveryPeriod";

    /// <summary>The longest environment name or period label, which approvals store.</summary>
    public const int MaxLength = 64;

    private RecoverySettings(string? environment, string? period, RecoveryHold hold)
    {
        Environment = environment;
        Period = period;
        Hold = environment is null || period is null ? RecoveryHold.Invalid : hold;
    }

    /// <summary>Null if it is not valid.</summary>
    public string? Environment { get; }

    /// <summary>Null if it is not valid. A new label ends every earlier approval.</summary>
    public string? Period { get; }

    public RecoveryHold Hold { get; }

    public static RecoverySettings Read(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return new RecoverySettings(
            Label(configuration[EnvironmentKey]),
            Label(configuration[PeriodKey]),
            configuration[HoldKey] switch
            {
                "off" => RecoveryHold.Off,
                "on" => RecoveryHold.On,
                "except_case_access" => RecoveryHold.ExceptCaseAccess,
                _ => RecoveryHold.Invalid
            });
    }

    public bool Holds(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);
        return Hold switch
        {
            RecoveryHold.Off => false,
            RecoveryHold.ExceptCaseAccess => !activity.IsCaseAccess,
            _ => true
        };
    }

    private static string? Label(string? value) =>
        value?.Trim() is { Length: > 0 and <= MaxLength } label ? label : null;
}

public static class RecoverySettingsExtensions
{
    public static IServiceCollection AddRecoverySettings(this IServiceCollection services)
    {
        services.TryAddSingleton(provider => RecoverySettings.Read(provider.GetRequiredService<IConfiguration>()));
        return services;
    }
}
