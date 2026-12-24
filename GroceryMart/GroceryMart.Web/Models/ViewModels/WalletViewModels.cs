namespace GroceryMart.Web.Models.ViewModels;

public class WalletEntryViewModel
{
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }          // + money in, - money out
    public string Note { get; set; } = string.Empty;
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
}

public class WalletViewModel
{
    public decimal Balance { get; set; }
    public List<WalletEntryViewModel> Entries { get; set; } = new();
}
