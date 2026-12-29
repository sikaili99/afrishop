namespace Grand.Web.Models.Catalog;

/// <summary>
///     The home page preview of a real creator store, and the creators shown beside it
/// </summary>
public class CreatorShowcaseModel
{
    public int CreatorCount { get; set; }
    public IList<CreatorCardModel> Creators { get; set; } = [];
    public CreatorCardModel? Featured { get; set; }
    public IList<ProductOverviewModel> Products { get; set; } = [];
}

public class CreatorCardModel
{
    public required string Name { get; set; }
    public required string SeName { get; set; }
    public string? Description { get; set; }
    public string? PictureUrl { get; set; }
}
