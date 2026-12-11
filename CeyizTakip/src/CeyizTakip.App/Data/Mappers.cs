using System.Globalization;
using CeyizTakip.App.Data.Local;
using CeyizTakip.App.Data.Remote;
using CeyizTakip.Core.Budget;
using CeyizTakip.Core.Models;

namespace CeyizTakip.App.Data;

/// <summary>Sunucu satırı (Remote) ↔ yerel satır (Local) ↔ Core modeli dönüşümleri.</summary>
public static class Mappers
{
    private const string DateFormat = "yyyy-MM-dd";

    public static string? ToDateText(DateOnly? date) =>
        date?.ToString(DateFormat, CultureInfo.InvariantCulture);

    public static DateOnly? ParseDate(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return null;
        // Sunucudan "2027-06-01" gelir; olası saat kısmı atılır.
        var datePart = text.Length > DateFormat.Length ? text[..DateFormat.Length] : text;
        return DateOnly.ParseExact(datePart, DateFormat, CultureInfo.InvariantCulture);
    }

    // ---- Couple ----

    public static LocalCouple ToLocal(Couple c) => new()
    {
        Id = c.Id, Name = c.Name, WeddingDate = ToDateText(c.WeddingDate),
        TotalBudgetKurus = Money.ToKurus(c.TotalBudget), InviteCode = c.InviteCode,
        CreatedBy = c.CreatedBy, CreatedAt = c.CreatedAt, UpdatedAt = c.UpdatedAt
    };

    public static Couple ToModel(LocalCouple c) => new()
    {
        Id = c.Id, Name = c.Name, WeddingDate = ParseDate(c.WeddingDate),
        TotalBudget = Money.FromKurus(c.TotalBudgetKurus), InviteCode = c.InviteCode,
        CreatedBy = c.CreatedBy, CreatedAt = c.CreatedAt, UpdatedAt = c.UpdatedAt
    };

    // ---- Category ----

    public static LocalCategory ToLocal(CategoryRecord r) => new()
    {
        Id = r.Id, CoupleId = r.CoupleId, Name = r.Name, Icon = r.Icon, SortOrder = r.SortOrder,
        UpdatedAt = r.UpdatedAt, DeletedAt = r.DeletedAt
    };

    public static CategoryRecord ToRecord(LocalCategory c) => new()
    {
        Id = c.Id, CoupleId = c.CoupleId, Name = c.Name, Icon = c.Icon, SortOrder = c.SortOrder,
        DeletedAt = c.DeletedAt
    };

    public static Category ToModel(LocalCategory c) => new()
    {
        Id = c.Id, CoupleId = c.CoupleId, Name = c.Name, Icon = c.Icon, SortOrder = c.SortOrder,
        UpdatedAt = c.UpdatedAt, DeletedAt = c.DeletedAt
    };

    // ---- Item ----

    public static LocalItem ToLocal(ItemRecord r) => new()
    {
        Id = r.Id, CoupleId = r.CoupleId, CategoryId = r.CategoryId, Name = r.Name, Quantity = r.Quantity,
        EstimatedPriceKurus = Money.ToKurus(r.EstimatedPrice), ActualPriceKurus = Money.ToKurus(r.ActualPrice),
        Status = r.Status, Priority = r.Priority, NeededBy = ToDateText(ParseDate(r.NeededBy)), Note = r.Note,
        CreatedBy = r.CreatedBy, UpdatedBy = r.UpdatedBy, CreatedAt = r.CreatedAt, UpdatedAt = r.UpdatedAt,
        DeletedAt = r.DeletedAt
    };

    public static LocalItem ToLocal(Item i) => new()
    {
        Id = i.Id, CoupleId = i.CoupleId, CategoryId = i.CategoryId, Name = i.Name, Quantity = i.Quantity,
        EstimatedPriceKurus = Money.ToKurus(i.EstimatedPrice), ActualPriceKurus = Money.ToKurus(i.ActualPrice),
        Status = i.Status.ToDb(), Priority = i.Priority.ToDb(), NeededBy = ToDateText(i.NeededBy), Note = i.Note,
        CreatedBy = i.CreatedBy, UpdatedBy = i.UpdatedBy, CreatedAt = i.CreatedAt, UpdatedAt = i.UpdatedAt,
        DeletedAt = i.DeletedAt
    };

    public static ItemRecord ToRecord(LocalItem i) => new()
    {
        Id = i.Id, CoupleId = i.CoupleId, CategoryId = i.CategoryId, Name = i.Name, Quantity = i.Quantity,
        EstimatedPrice = Money.FromKurus(i.EstimatedPriceKurus), ActualPrice = Money.FromKurus(i.ActualPriceKurus),
        Status = i.Status, Priority = i.Priority, NeededBy = i.NeededBy, Note = i.Note, DeletedAt = i.DeletedAt
    };

    public static Item ToModel(LocalItem i) => new()
    {
        Id = i.Id, CoupleId = i.CoupleId, CategoryId = i.CategoryId, Name = i.Name, Quantity = i.Quantity,
        EstimatedPrice = Money.FromKurus(i.EstimatedPriceKurus), ActualPrice = Money.FromKurus(i.ActualPriceKurus),
        Status = DbValues.ParseStatus(i.Status), Priority = DbValues.ParsePriority(i.Priority),
        NeededBy = ParseDate(i.NeededBy), Note = i.Note, CreatedBy = i.CreatedBy, UpdatedBy = i.UpdatedBy,
        CreatedAt = i.CreatedAt, UpdatedAt = i.UpdatedAt, DeletedAt = i.DeletedAt
    };
}
