namespace Annotate.Plans.Domain;

/// <summary>The folders of one project as a map from folder id to parent id.</summary>
internal sealed class FolderTree(IReadOnlyDictionary<string, string?> parents)
{
    public const string CycleError = "A folder cannot move into itself or a folder inside it.";

    public bool Contains(string id) => parents.ContainsKey(id);

    /// <summary>True when <paramref name="id"/> is <paramref name="root"/> or sits somewhere under it.</summary>
    public bool Within(string id, string root)
    {
        string? current = id;
        for (int steps = 0; current is not null && steps <= parents.Count; steps++)
        {
            if (current == root)
            {
                return true;
            }

            current = parents.GetValueOrDefault(current);
        }

        return false;
    }

    /// <summary>Refuses a parent that is the folder itself or one of its descendants.</summary>
    public string? RejectMove(string id, string? parent) =>
        parent is not null && Within(parent, id) ? CycleError : null;

    /// <summary><paramref name="root"/> and every folder under it.</summary>
    public IReadOnlyList<string> Subtree(string root) =>
        parents.Keys.Where(id => Within(id, root)).ToArray();
}