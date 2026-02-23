namespace Prefab.Web.Client.Models.Shared;

/// <summary>
/// Represents a monetary amount with its associated currency.
/// </summary>
public sealed class MoneyModel
{
    public decimal Amount { get; set; }

    public string Currency { get; set; } = "USD";
}

