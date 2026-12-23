namespace DinnerPicker.Data.Import;

public class ImportSummary
{
    private const int MaxFailureReasons = 10;

    private readonly List<string> _failureReasons = [];

    public int Read { get; internal set; }
    public int Inserted { get; internal set; }
    public int Updated { get; internal set; }
    public int Unchanged { get; internal set; }
    public int Failed { get; private set; }

    /// <summary>The first few only.</summary>
    public IReadOnlyList<string> FailureReasons => _failureReasons;

    internal void AddFailure(int lineNumber, string reason)
    {
        Failed++;
        if (_failureReasons.Count < MaxFailureReasons)
        {
            _failureReasons.Add($"line {lineNumber}: {reason}");
        }
    }

    public override string ToString() =>
        $"{Read} read, {Inserted} inserted, {Updated} updated, {Unchanged} unchanged, {Failed} failed";
}
