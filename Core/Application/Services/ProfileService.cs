using Microsoft.EntityFrameworkCore;
using REAL_ESTATE_CLEAN.Core.Persistence;

namespace REAL_ESTATE_CLEAN.Core.Application.Services;

public class ProfileService
{
    private readonly AppDbContext _context;

    public ProfileService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AppUser?> GetProfile(int userId)
    {
        return await _context.Users
            .FirstOrDefaultAsync(x => x.Id == userId);
    }

    public async Task<bool> UpdateProfile(
        int userId,
        string firstName,
        string lastName,
        string email,
        string phoneNumber)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(x => x.Id == userId);

        if (user is null)
            return false;

        firstName = firstName.Trim();
        lastName = lastName.Trim();
        email = email.Trim();
        phoneNumber = phoneNumber.Trim();

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var emailExists = await _context.Users
            .AnyAsync(x =>
                x.Id != userId &&
                x.Email == email);

        if (emailExists)
            return false;

        var updated = await _context.Users
            .Where(x => x.Id == userId &&
                        x.Email == user.Email)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.FirstName, firstName)
                .SetProperty(x => x.LastName, lastName)
                .SetProperty(x => x.PhoneNumber, phoneNumber)
                .SetProperty(x => x.VerifiedEmail,
                    x => x.Email == email ? x.VerifiedEmail : null)
                .SetProperty(x => x.EmailVerifiedAtUtc,
                    x => x.Email == email ? x.EmailVerifiedAtUtc : null)
                .SetProperty(x => x.EmailVerificationTokenHash,
                    x => x.Email == email ? x.EmailVerificationTokenHash : null)
                .SetProperty(x => x.EmailVerificationExpiresAtUtc,
                    x => x.Email == email ? x.EmailVerificationExpiresAtUtc : null)
                .SetProperty(x => x.Email, email));

        _context.Entry(user).State = EntityState.Detached;

        return updated == 1;
    }
}
