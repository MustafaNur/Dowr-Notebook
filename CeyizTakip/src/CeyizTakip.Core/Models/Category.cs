namespace CeyizTakip.Core.Models;

public class Category
{
    public Guid Id { get; set; }
    public Guid CoupleId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Kategori simgesi (emoji).</summary>
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    /// <summary>Doluysa kategori silinmiştir (yumuşak silme).</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public bool IsDeleted => DeletedAt is not null;
}
