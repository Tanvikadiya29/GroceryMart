using GroceryMart.Web.Models;
using GroceryMart.Web.Models.Entities;
using GroceryMart.Web.Models.Enums;
using GroceryMart.Web.Models.ViewModels;
using GroceryMart.Web.Repositories.Interfaces;
using GroceryMart.Web.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GroceryMart.Web.Services.Implementations;

public class AddressService : IAddressService
{
    private readonly IAddressRepository _repo;
    public AddressService(IAddressRepository repo) => _repo = repo;

    private static AddressFormViewModel ToForm(UserAddress a) => new()
    {
        Id = a.Id, Type = (AddressType)a.Type, Label = a.Label, RecipientName = a.RecipientName,
        AddressLine = a.AddressLine, City = a.City, Pincode = a.Pincode
    };

    public async Task<List<AddressFormViewModel>> ListAsync(string userId) =>
        (await _repo.ListAsync(userId)).Select(ToForm).ToList();

    public async Task<AddressFormViewModel?> GetFormAsync(string userId, int? id)
    {
        AddressFormViewModel form;
        if (id is null) form = new AddressFormViewModel { Type = AddressType.Other };
        else
        {
            var address = await _repo.GetAsync(userId, id.Value);
            if (address is null) return null;          // somebody else's id looks exactly like a missing one
            form = ToForm(address);
        }

        // The address being edited does not count against its own type.
        form.HasHome = await _repo.TypeExistsAsync(userId, (int)AddressType.Home, id);
        form.HasWork = await _repo.TypeExistsAsync(userId, (int)AddressType.Work, id);
        return form;
    }

    public async Task<ServiceResult> SaveAsync(string userId, AddressFormViewModel f)
    {
        if (!Enum.IsDefined(f.Type)) return new ServiceResult(false, "Choose a valid address type.");

        // One Home and one Work per user (the database enforces it too; this gives a friendly message first).
        if (f.Type != AddressType.Other && await _repo.TypeExistsAsync(userId, (int)f.Type, f.Id == 0 ? null : f.Id))
            return new ServiceResult(false, $"You already have a {f.Type} address. Edit it instead, or save this one as Other.");

        var now = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        var label = f.Type == AddressType.Other && !string.IsNullOrWhiteSpace(f.Label) ? f.Label.Trim() : null;

        try
        {
            if (f.Id == 0)
            {
                await _repo.AddAsync(new UserAddress
                {
                    UserId = userId, Type = (int)f.Type, Label = label,
                    RecipientName = f.RecipientName.Trim(), AddressLine = f.AddressLine.Trim(),
                    City = f.City.Trim(), Pincode = f.Pincode.Trim(), CreatedAt = now, UpdatedAt = now
                });
            }
            else
            {
                var a = await _repo.GetAsync(userId, f.Id);
                if (a is null) return new ServiceResult(false, "Address not found.");
                a.Type = (int)f.Type; a.Label = label;
                a.RecipientName = f.RecipientName.Trim(); a.AddressLine = f.AddressLine.Trim();
                a.City = f.City.Trim(); a.Pincode = f.Pincode.Trim(); a.UpdatedAt = now;
                await _repo.SaveAsync();
            }
        }
        catch (DbUpdateException)
        {
            // Two requests racing for the same Home/Work slot: the unique index said no.
            return new ServiceResult(false, $"You already have a {f.Type} address.");
        }
        return new ServiceResult(true);
    }

    public async Task<bool> DeleteAsync(string userId, int id)
    {
        var a = await _repo.GetAsync(userId, id);
        if (a is null) return false;
        await _repo.DeleteAsync(a);
        return true;
    }
}
