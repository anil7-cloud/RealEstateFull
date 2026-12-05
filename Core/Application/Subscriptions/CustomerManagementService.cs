using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Infrastructure.Auth;

namespace REAL_ESTATE_CLEAN.Core.Application.Subscriptions;

public sealed record CustomerQuotaResult(
    string PlanName,
    int? Limit,
    int Used,
    int? Remaining,
    bool CanAdd
);

public sealed class CustomerManagementService
{
    private readonly AppDbContext _db;
    private readonly PackageService _packages;
    private readonly CurrentUserService _currentUser;

    public CustomerManagementService(
        AppDbContext db,
        PackageService packages,
        CurrentUserService currentUser)
    {
        _db = db;
        _packages = packages;
        _currentUser = currentUser;
    }

    private int GetUserId()
    {
        if (!_currentUser.IsAuthenticated ||
            !_currentUser.UserId.HasValue ||
            _currentUser.UserId.Value <= 0)
        {
            throw new UnauthorizedAccessException(
                "Giriş yapmanız gerekmektedir.");
        }

        return _currentUser.UserId.Value;
    }

    public async Task<CustomerQuotaResult> GetQuotaAsync()
    {
        var userId = GetUserId();

        var plan = await _packages.GetCurrentPlanAsync(userId);

        var used = await _db.CustomerLeads
            .CountAsync(x => x.OwnerUserId == userId);

        used += await _db.Leads
            .CountAsync(x => x.AppUserId == userId);

        int? remaining = plan.CustomerLimit.HasValue
            ? Math.Max(0, plan.CustomerLimit.Value - used)
            : null;

        return new CustomerQuotaResult(
            plan.Name,
            plan.CustomerLimit,
            used,
            remaining,
            !plan.CustomerLimit.HasValue ||
            used < plan.CustomerLimit.Value
        );
    }

    public async Task<List<CustomerLead>> GetAllAsync()
    {
        var userId = GetUserId();

        return await _db.CustomerLeads
            .AsNoTracking()
            .Where(x => x.OwnerUserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<CustomerLead?> GetByIdAsync(Guid id)
    {
        var userId = GetUserId();

        return await _db.CustomerLeads
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.OwnerUserId == userId);
    }

    public async Task<CustomerLead> CreateAsync(
        CustomerLead input)
    {
        var userId = GetUserId();

        if (string.IsNullOrWhiteSpace(input.FullName))
        {
            throw new InvalidOperationException(
                "Müşteri adı zorunludur.");
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        try
        {
            if (!await _db.Users.AnyAsync(x => x.Id == userId))
            {
                throw new UnauthorizedAccessException(
                    "Kullanıcı bulunamadı.");
            }

            var quota = await GetQuotaAsync();

            if (!quota.CanAdd)
            {
                throw new InvalidOperationException(
                    $"{quota.PlanName} paketinin müşteri " +
                    $"limitine ulaştınız. Limit: {quota.Limit}");
            }

            var customer = new CustomerLead
            {
                Id = Guid.NewGuid(),
                OwnerUserId = userId,
                FullName = input.FullName.Trim(),
                PhoneNumber = input.PhoneNumber.Trim(),
                Email = input.Email.Trim(),
                Source = input.Source.Trim(),
                Status = "New",
                Notes = input.Notes,
                CreatedAt = DateTime.UtcNow
            };

            _db.CustomerLeads.Add(customer);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return customer;
        }
        catch
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        CustomerLead input)
    {
        var userId = GetUserId();

        var customer = await _db.CustomerLeads
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.OwnerUserId == userId);

        if (customer == null)
            return false;

        if (string.IsNullOrWhiteSpace(input.FullName))
        {
            throw new InvalidOperationException(
                "Müşteri adı zorunludur.");
        }

        customer.FullName = input.FullName.Trim();
        customer.PhoneNumber = input.PhoneNumber.Trim();
        customer.Email = input.Email.Trim();
        customer.Source = input.Source.Trim();
        customer.Status = input.Status.Trim();
        customer.Notes = input.Notes;
        customer.LastContactDate = input.LastContactDate;

        await _db.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var userId = GetUserId();

        var customer = await _db.CustomerLeads
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.OwnerUserId == userId);

        if (customer == null)
            return false;

        _db.CustomerLeads.Remove(customer);

        await _db.SaveChangesAsync();

        return true;
    }
}
