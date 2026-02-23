namespace Prefab.Web.Client.Models;

public class CategoryModel
{
    public Guid Id { get; set; }

    public Guid? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ParentName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}
