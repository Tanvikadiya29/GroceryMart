using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

public interface IOtpRepository
{
    Task<OtpRequest?> GetLatestAsync(string userId, int purpose);          // tracked
    Task<int> CountSinceAsync(string userId, int purpose, DateTime since);
    Task AddAsync(OtpRequest otp);                                          // closes any older open codes first
    Task SaveAsync();
    Task DeleteAsync(OtpRequest otp);
}
