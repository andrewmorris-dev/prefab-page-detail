namespace Prefab.Web.Client.Models;

public class CategoryListItemModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string ParentName { get; set; } = string.Empty;
}
