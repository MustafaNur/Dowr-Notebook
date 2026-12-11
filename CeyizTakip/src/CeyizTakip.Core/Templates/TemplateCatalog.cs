using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CeyizTakip.Core.Models;

namespace CeyizTakip.Core.Templates;

/// <summary>Şablondaki bir ürün. Fiyat yok; kullanıcı kendi tahminini girer.</summary>
public sealed record TemplateItem(string Name, int Quantity, ItemPriority Priority);

/// <summary>Şablondaki bir kategori ve önerilen ürünleri.</summary>
public sealed record TemplateCategory(string Name, string Icon, int SortOrder, IReadOnlyList<TemplateItem> Items);

/// <summary>
/// Hazır çeyiz listesini (Templates/ceyiz-template.json) okur.
/// JSON, derlemenin içine gömülüdür (EmbeddedResource); dosya yolu gerekmez.
/// </summary>
public static class TemplateCatalog
{
    private const string ResourceName = "CeyizTakip.Core.Templates.ceyiz-template.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private static readonly Lazy<IReadOnlyList<TemplateCategory>> Cached = new(LoadEmbedded);

    /// <summary>Gömülü şablon (bir kez okunur, sonra önbellekten gelir).</summary>
    public static IReadOnlyList<TemplateCategory> Default => Cached.Value;

    /// <summary>Verilen JSON metnini şablona çevirir.</summary>
    public static IReadOnlyList<TemplateCategory> Parse(string json)
    {
        var file = JsonSerializer.Deserialize<TemplateFile>(json, Options)
                   ?? throw new InvalidDataException("Şablon dosyası boş.");
        return file.Categories.OrderBy(c => c.SortOrder).ToList();
    }

    /// <summary>
    /// Kullanıcının seçtiği şablon ürünlerinden gerçek kategori ve ürün nesneleri üretir.
    /// Seçilen ürünü olmayan kategoriler atlanır. Id'ler burada üretilir.
    /// </summary>
    public static (List<Category> Categories, List<Item> Items) CreateForCouple(
        Guid coupleId, Guid userId, IEnumerable<(TemplateCategory Category, TemplateItem Item)> selected,
        DateTimeOffset now)
    {
        var categories = new List<Category>();
        var items = new List<Item>();
        var byName = new Dictionary<string, Category>();

        foreach (var (tc, ti) in selected)
        {
            if (!byName.TryGetValue(tc.Name, out var category))
            {
                category = new Category
                {
                    Id = Guid.NewGuid(), CoupleId = coupleId, Name = tc.Name, Icon = tc.Icon,
                    SortOrder = tc.SortOrder, UpdatedAt = now
                };
                byName[tc.Name] = category;
                categories.Add(category);
            }

            items.Add(new Item
            {
                Id = Guid.NewGuid(), CoupleId = coupleId, CategoryId = category.Id, Name = ti.Name,
                Quantity = ti.Quantity, Priority = ti.Priority, Status = ItemStatus.ToBuy,
                CreatedBy = userId, UpdatedBy = userId, CreatedAt = now, UpdatedAt = now
            });
        }

        return (categories, items);
    }

    private static IReadOnlyList<TemplateCategory> LoadEmbedded()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"Gömülü kaynak bulunamadı: {ResourceName}");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    private sealed record TemplateFile(int Version, List<TemplateCategory> Categories);
}
