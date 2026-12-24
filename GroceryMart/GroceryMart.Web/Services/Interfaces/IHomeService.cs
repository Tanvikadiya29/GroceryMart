using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public interface IHomeService
{
    Task<HomeViewModel> GetHomeAsync();
}
