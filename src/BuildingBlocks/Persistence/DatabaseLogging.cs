using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Origin.BuildingBlocks.Persistence;

public static class DatabaseLogging
{
    /// <summary>
    /// Turns off the EF Core categories that log exceptions, which can repeat submitted values.
    /// For hosts that take user input. The caller's own handler reports the failure without the message.
    /// </summary>
    public static ILoggingBuilder HideDatabaseErrorMessages(this ILoggingBuilder logging)
    {
        ArgumentNullException.ThrowIfNull(logging);
        return logging.HideCategories([.. ((string[])["Query", "Update", "Database.Command"])
            .Select(category => $"Microsoft.EntityFrameworkCore.{category}")]);
    }

    /// <summary>Turns off categories that can repeat private values, at every level.</summary>
    public static ILoggingBuilder HideCategories(this ILoggingBuilder logging, params string[] categories)
    {
        ArgumentNullException.ThrowIfNull(logging);
        ArgumentNullException.ThrowIfNull(categories);

        // A rule for one provider outranks a general one, and Windows hosts add such a rule for the Event Log.
        // So this runs after all other configuration and covers every provider that has rules of its own.
        logging.Services.PostConfigure<LoggerFilterOptions>(options =>
        {
            foreach (var provider in options.Rules.Select(rule => rule.ProviderName).Append(null).Distinct().ToList())
            {
                foreach (var category in categories)
                    options.Rules.Add(new LoggerFilterRule(provider, category, LogLevel.None, filter: null));
            }
        });

        return logging;
    }
}