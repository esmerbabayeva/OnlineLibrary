namespace Liber.Application.Files;

/// <summary>Removes files that were already written when the rest of the operation did not succeed.</summary>
internal sealed class SavedFiles : IDisposable
{
    private readonly List<Action> _removals = [];

    public void Add(Action remove) => _removals.Add(remove);

    public void Keep() => _removals.Clear();

    public void Dispose() => _removals.ForEach(remove => remove());
}
