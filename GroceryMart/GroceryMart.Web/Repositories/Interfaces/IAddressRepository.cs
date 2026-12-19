using GroceryMart.Web.Models.Entities;

namespace GroceryMart.Web.Repositories.Interfaces;

// Every method takes the userId: a customer can only ever reach their OWN addresses.
public interface IAddressRepository
{
    Task<List<UserAddress>> ListAsync(string userId);
    Task<UserAddress?> GetAsync(string userId, int id);                    // tracked, ready to edit
    Task<bool> TypeExistsAsync(string userId, int type, int? exceptId);    // for the one-Home / one-Work rule
    Task AddAsync(UserAddress address);
    Task SaveAsync();
    Task DeleteAsync(UserAddress address);
}
