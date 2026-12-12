using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class LeadInvoiceService
{
    private readonly AppDbContext _context;

    public LeadInvoiceService(AppDbContext context)
    {
        _context = context;
    }


    public async Task<LeadInvoice> CreateAsync(
        LeadInvoice invoice)
    {
        invoice.CreatedAt = DateTime.UtcNow;
        if (invoice.TotalAmount <= 0)
            throw new ArgumentException("Invalid invoice total.");

        invoice.PaidAmount = 0;
        invoice.Status = "Pending";

        _context.LeadInvoices.Add(invoice);

        await _context.SaveChangesAsync();

        return invoice;
    }


    public async Task<List<LeadInvoice>> GetByLeadAsync(
        int leadId)
    {
        return await _context.LeadInvoices
            .Where(x => x.LeadId == leadId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }


    public async Task<LeadInvoice?> GetByIdAsync(
        int id)
    {
        return await _context.LeadInvoices
            .FirstOrDefaultAsync(x => x.Id == id);
    }


    public async Task<bool> PayAsync(
        int id, decimal amount)
    {
        if (amount <= 0)
            return false;

        var invoice = await _context.LeadInvoices
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);

        if (invoice == null ||
            !invoice.IsActive ||
            invoice.TotalAmount <= 0 ||
            invoice.PaidAmount < 0 ||
            invoice.PaidAmount >= invoice.TotalAmount ||
            (invoice.Status != "Pending" &&
             invoice.Status != "Partial") ||
            amount > invoice.TotalAmount - invoice.PaidAmount)
            return false;

        var paid = invoice.PaidAmount + amount;
        var status = paid == invoice.TotalAmount
            ? "Paid" : "Partial";

        var affected = await _context.LeadInvoices
            .Where(x => x.Id == id &&
                x.IsActive &&
                x.TotalAmount == invoice.TotalAmount &&
                x.PaidAmount == invoice.PaidAmount &&
                x.Status == invoice.Status &&
                x.UpdatedAt == invoice.UpdatedAt)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.PaidAmount, paid)
                .SetProperty(x => x.Status, status)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }

    public async Task<bool> UpdateAsync(LeadInvoice updated)
    {
        if (updated.TotalAmount <= 0 ||
            (updated.Status != "Pending" &&
             updated.Status != "Draft" &&
             updated.Status != "Cancelled"))
            return false;

        var affected = await _context.LeadInvoices
            .Where(x => x.Id == updated.Id &&
                x.IsActive &&
                x.PaidAmount == 0 &&
                (x.Status == "Pending" ||
                 x.Status == "Draft"))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.TotalAmount, updated.TotalAmount)
                .SetProperty(x => x.DueDate, updated.DueDate)
                .SetProperty(x => x.Status, updated.Status)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow));

        return affected == 1;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var affected = await _context.LeadInvoices
            .Where(x => x.Id == id &&
                x.PaidAmount == 0 &&
                (x.Status == "Pending" ||
                 x.Status == "Draft" ||
                 x.Status == "Cancelled"))
            .ExecuteDeleteAsync();

        return affected == 1;
    }
}
