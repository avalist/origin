using FluentValidation.Internal;

namespace Origin.BuildingBlocks.Messaging;

/// <summary>
/// Validation messages reach the client, so they must not repeat submitted values. Some built-in FluentValidation
/// messages do. This replaces any message whose template asks for a value.
/// </summary>
internal sealed class SafeMessageFormatter : MessageFormatter
{
    internal const string GenericMessage = "The value is not valid";

    // A comparison value can come from another submitted field.
    private static readonly string[] ValuePlaceholders = ["{PropertyValue", "{ComparisonValue"];

    public override string BuildMessage(string messageTemplate) =>
        ValuePlaceholders.Any(placeholder => messageTemplate.Contains(placeholder, StringComparison.Ordinal))
            ? GenericMessage
            : base.BuildMessage(messageTemplate);
}
