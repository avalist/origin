using Origin.BuildingBlocks.Security;

namespace Origin.OperatorCli;

internal enum Verb
{
    Add,
    Reset,
    Revoke
}

internal static class Arguments
{
    public const string Usage = """
        Usage:
          OperatorCli add    --email <email> --by <name> --reason <text>
          OperatorCli reset  --email <email> --by <name> --reason <text>
          OperatorCli revoke --email <email> --by <name> --reason <text>

        add creates an operator. reset and revoke work on any account, of an operator or of a brand user.
        """;

    /// <summary>
    /// A missing option is left empty, so that the module refuses it with its own message.
    /// Returns null for anything else that is not the documented form.
    /// </summary>
    public static (Verb Verb, OperatorCommand Command)? Parse(IReadOnlyList<string> args)
    {
        if (args.Count % 2 != 1 || !Enum.TryParse<Verb>(args[0], ignoreCase: true, out var verb)
            || !Enum.IsDefined(verb) || !string.Equals(args[0], verb.ToString(), StringComparison.OrdinalIgnoreCase))
            return null;

        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 1; index < args.Count; index += 2)
        {
            if (args[index] is not ("--email" or "--by" or "--reason") || !options.TryAdd(args[index], args[index + 1]))
                return null;
        }

        return (verb, new OperatorCommand(
            options.GetValueOrDefault("--email", ""),
            options.GetValueOrDefault("--by", ""),
            options.GetValueOrDefault("--reason", "")));
    }
}
