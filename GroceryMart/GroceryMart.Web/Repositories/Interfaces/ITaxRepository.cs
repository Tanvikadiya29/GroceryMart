using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface ITaxRepository
{
    Task<List<TaxConfig>> GetAllAsync();                 // with Category loaded
    Task<TaxConfig?> GetByIdAsync(int id);               // tracked
    Task AddAsync(TaxConfig tax);
    Task RemoveAsync(TaxConfig tax);
    Task SaveAsync();
}
