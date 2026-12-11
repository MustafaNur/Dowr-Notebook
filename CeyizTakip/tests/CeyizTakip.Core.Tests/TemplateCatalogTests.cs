using CeyizTakip.Core.Models;
using CeyizTakip.Core.Templates;

namespace CeyizTakip.Core.Tests;

public class TemplateCatalogTests
{
    [Fact]
    public void Default_LoadsEmbeddedTemplate()
    {
        var categories = TemplateCatalog.Default;

        Assert.NotEmpty(categories);
        Assert.Contains(categories, c => c.Name == "Mutfak Gereçleri");
        Assert.All(categories, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.Name));
            Assert.NotEmpty(c.Items);
            Assert.All(c.Items, i => Assert.True(i.Quantity > 0));
        });
    }

    [Fact]
    public void Default_HasUniqueNamesAndSortOrder()
    {
        var categories = TemplateCatalog.Default;
        Assert.Equal(categories.Count, categories.Select(c => c.Name).Distinct().Count());
        Assert.Equal(categories.OrderBy(c => c.SortOrder).Select(c => c.Name), categories.Select(c => c.Name));
        Assert.All(categories, c =>
            Assert.Equal(c.Items.Count, c.Items.Select(i => i.Name).Distinct().Count()));
    }

    [Fact]
    public void Parse_ReadsPriorityAsText()
    {
        const string json = """
        { "version": 1, "categories": [
          { "name": "Banyo", "icon": "🛁", "sortOrder": 0,
            "items": [ { "name": "Havlu", "quantity": 2, "priority": "high" } ] } ] }
        """;

        var item = TemplateCatalog.Parse(json)[0].Items[0];
        Assert.Equal(new TemplateItem("Havlu", 2, ItemPriority.High), item);
    }

    [Fact]
    public void CreateForCouple_GroupsSelectedItemsUnderCategories()
    {
        var kitchen = TemplateCatalog.Default.First(c => c.Name == "Mutfak Gereçleri");
        var bath = TemplateCatalog.Default.First(c => c.Name == "Banyo");
        Guid couple = Guid.NewGuid(), user = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var (cats, items) = TemplateCatalog.CreateForCouple(couple, user,
            [(kitchen, kitchen.Items[0]), (kitchen, kitchen.Items[1]), (bath, bath.Items[0])], now);

        Assert.Equal(2, cats.Count);
        Assert.Equal(3, items.Count);
        Assert.All(items, i =>
        {
            Assert.Equal(couple, i.CoupleId);
            Assert.Equal(user, i.CreatedBy);
            Assert.Equal(ItemStatus.ToBuy, i.Status);
        });
        Assert.Equal(2, items.Count(i => i.CategoryId == cats.Single(c => c.Name == "Mutfak Gereçleri").Id));
    }
}
