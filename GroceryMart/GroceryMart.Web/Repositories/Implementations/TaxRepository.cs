using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class TaxRepository : ITaxRepository
{
    private readonly GroceryMartDbContext _db;

    public TaxRepository(GroceryMartDbContext db) => _db = db;

    public Task<List<TaxConfig>> GetAllAsync() =>
        _db.TaxConfigs
            .AsNoTracking()
            .Include(t => t.Category)
            .OrderBy(t => t.Type).ThenBy(t => t.Name)
            .ToListAsync();

    public Task<TaxConfig?> GetByIdAsync(int id) =>
        _db.TaxConfigs.FirstOrDefaultAsync(t => t.Id == id);

    public async Task AddAsync(TaxConfig tax)
    {
        _db.TaxConfigs.Add(tax);
        await _db.SaveChangesAsync();
    }

    public async Task RemoveAsync(TaxConfig tax)
    {
        _db.TaxConfigs.Remove(tax);   // safe: orders keep their own copy of tax name/rate/amount
        await _db.SaveChangesAsync();
    }

    public Task SaveAsync() => _db.SaveChangesAsync();
}
