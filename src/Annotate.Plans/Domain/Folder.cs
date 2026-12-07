namespace Annotate.Plans.Domain;

internal sealed class Folder
{
    public string Id { get; private set; }

    public string ProjectId { get; private set; }

    public string? ParentId { get; private set; }

    public string Name { get; private set; }

    public Folder(string id, string projectId, string? parentId, string name)
    {
        Id = id;
        ProjectId = projectId;
        ParentId = parentId;
        Name = name;
    }

    public void Rename(string name) => Name = name;

    public void MoveTo(string? parentId) => ParentId = parentId;

    private Folder()
    {
        Id = "";
        ProjectId = "";
        Name = "";
    }
}