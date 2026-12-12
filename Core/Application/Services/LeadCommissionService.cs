using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadCommissionService
{
    private readonly AppDbContext _context;

    public LeadCommissionService(AppDbContext context)
    {
        _context = context;
    }


    public async Task<LeadCommission> CreateAsync(
        int leadId,
        int propertyId,
        decimal salePrice,
        decimal commissionRate)
    {
        if (leadId <= 0 || propertyId <= 0 ||
            salePrice <= 0 || salePrice > 1000000000000m ||
            commissionRate <= 0 || commissionRate > 100)
            throw new ArgumentException("Invalid commission details.");

        var commissionAmount = Math.Round(
            salePrice * commissionRate / 100,
            2,
            MidpointRounding.AwayFromZero);

        if (commissionAmount <= 0)
            throw new ArgumentException("Invalid commission amount.");

        var commission = new LeadCommission
        {
            LeadId = leadId,
            PropertyId = propertyId,
            SalePrice = salePrice,
            CommissionRate = commissionRate,
            CommissionAmount = commissionAmount,
            PaidAmount = 0,
            RemainingAmount = commissionAmount,
            Status = "Pending",
            Notes = string.Empty,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.LeadCommissions.Add(commission);

        await _context.SaveChangesAsync();

        return commission;
    }


    public async Task<List<LeadCommission>> GetByLeadAsync(
        int leadId)
    {
        return await _context.LeadCommissions
            .Where(x => x.LeadId == leadId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }


    public async Task<bool> PayAsync(
        int id,
        decimal amount)
    {
        if (id <= 0 || amount <= 0 ||
            Math.Round(amount, 2) != amount)
            return false;

        var commission = await _context.LeadCommissions
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (commission is null ||
            !commission.IsActive ||
            commission.CommissionAmount <= 0 ||
            commission.PaidAmount < 0 ||
            commission.PaidAmount >= commission.CommissionAmount ||
            commission.RemainingAmount !=
                commission.CommissionAmount - commission.PaidAmount ||
            (commission.Status != "Pending" &&
             commission.Status != "Partial") ||
            amount > commission.RemainingAmount)
            return false;

        var paid = commission.PaidAmount + amount;
        var remaining = commission.CommissionAmount - paid;
        var status = remaining == 0 ? "Paid" : "Partial";
        var now = DateTime.UtcNow;

        DateTime? paymentDate = remaining == 0
            ? now
            : commission.PaymentDate;

        var affected = await _context.LeadCommissions
            .Where(x =>
                x.Id == id &&
                x.IsActive &&
                x.Status == commission.Status &&
                x.CommissionAmount == commission.CommissionAmount &&
                x.PaidAmount == commission.PaidAmount &&
                x.RemainingAmount == commission.RemainingAmount &&
                x.UpdatedAt == commission.UpdatedAt)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.PaidAmount, paid)
                .SetProperty(x => x.RemainingAmount, remaining)
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.PaymentDate, paymentDate)
                .SetProperty(x => x.UpdatedAt, now));

        return affected == 1;
    }
}
