namespace Catori.Studio.Dev.UserControls.Objects.CodeGenerators;

public sealed class GenerationFailureCollector
{
    private readonly List<Exception> failures = [];

    public void Add(string location, string scene, string item, long itemId, Exception exception)
    {
        string context = $"{location} / Scene '{scene}' / {item} (ID {itemId})";
        exception.Data["ItemName"] = item;
        exception.Data["ItemId"] = itemId;
        CodeGenCommon.LogFailure(context, exception);
        failures.Add(new InvalidOperationException(context + ": " + exception.Message, exception));
    }

    public void ThrowIfAny()
    {
        if (failures.Count == 0)
        {
            return;
        }
        string message = $"{failures.Count} generation failure(s):" + Environment.NewLine
            + string.Join(Environment.NewLine, failures.Select((failure, index) => $"{index + 1}. {failure.Message}"));
        throw new InvalidOperationException(message, new AggregateException(failures));
    }
}
