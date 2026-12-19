using GroceryMart.Web.Data;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Repositories.Implementations;

public class OtpRepository : IOtpRepository
{
    private readonly GroceryMartDbContext _db;
    public OtpRepository(GroceryMartDbContext db) => _db = db;

    public Task<OtpRequest?> GetLatestAsync(string userId, int purpose) =>
        _db.OtpRequests.Where(o => o.UserId == userId && o.Purpose == purpose)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id).FirstOrDefaultAsync();

    public Task<int> CountSinceAsync(string userId, int purpose, DateTime since) =>
        _db.OtpRequests.CountAsync(o => o.UserId == userId && o.Purpose == purpose && o.CreatedAt >= since);

    public async Task AddAsync(OtpRequest otp)
    {
        // Only the newest code may work: close every older open one for this user and purpose.
        await _db.OtpRequests.Where(o => o.UserId == otp.UserId && o.Purpose == otp.Purpose && !o.IsUsed)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.IsUsed, true));
        _db.OtpRequests.Add(otp);
        await _db.SaveChangesAsync();
    }

    public Task SaveAsync() => _db.SaveChangesAsync();

    public async Task DeleteAsync(OtpRequest otp)
    {
        _db.OtpRequests.Remove(otp);
        await _db.SaveChangesAsync();
    }
}
