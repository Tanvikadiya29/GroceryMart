using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class AddressRepository : IAddressRepository
{
    private readonly GroceryMartDbContext _db;
    public AddressRepository(GroceryMartDbContext db) => _db = db;

    // Home first, then Work, then Others (oldest first).
    public Task<List<UserAddress>> ListAsync(string userId) =>
        _db.UserAddresses.AsNoTracking().Where(a => a.UserId == userId)
            .OrderBy(a => a.Type).ThenBy(a => a.Id).ToListAsync();

    public Task<UserAddress?> GetAsync(string userId, int id) =>
        _db.UserAddresses.FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

    public Task<bool> TypeExistsAsync(string userId, int type, int? exceptId) =>
        _db.UserAddresses.AnyAsync(a => a.UserId == userId && a.Type == type && (exceptId == null || a.Id != exceptId));

    public async Task AddAsync(UserAddress address)
    {
        _db.UserAddresses.Add(address);
        await _db.SaveChangesAsync();
    }

    public Task SaveAsync() => _db.SaveChangesAsync();

    public async Task DeleteAsync(UserAddress address)
    {
        _db.UserAddresses.Remove(address);
        await _db.SaveChangesAsync();
    }
}
