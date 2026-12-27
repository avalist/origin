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

        // A rule for one provider outranks a general one, and Windows hosts add such a rule for the Event Log.
        // So this runs after all other configuration and covers every provider that has rules of its own.
        logging.Services.PostConfigure<LoggerFilterOptions>(options =>
        {
            foreach (var provider in options.Rules.Select(rule => rule.ProviderName).Append(null).Distinct().ToList())
            {
                foreach (var category in (string[])["Query", "Update", "Database.Command"])
                {
                    options.Rules.Add(new LoggerFilterRule(
                        provider, $"Microsoft.EntityFrameworkCore.{category}", LogLevel.None, filter: null));
                }
            }
        });

        return logging;
    }
}