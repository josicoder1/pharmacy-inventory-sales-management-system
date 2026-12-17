using Microsoft.EntityFrameworkCore;
using PharmaCare.API.Data;
using PharmaCare.API.Entities;
using PharmaCare.API.Helpers;

namespace PharmaCare.API.Seed;

/// <summary>
/// Idempotent database seed for roles, single-row system settings, and initial demo staff accounts.
/// </summary>
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();

        // 1. Seed UserRoles
        if (!await db.UserRoles.AnyAsync())
        {
            db.UserRoles.AddRange(
                new UserRole { RoleName = "Administrator", Description = "Pharmacy manager / owner with full system access." },
                new UserRole { RoleName = "Pharmacist", Description = "Handles purchasing, stock receiving, dispensing, stocktakes, and returns." },
                new UserRole { RoleName = "Cashier", Description = "Works at the counter recording sales, printing receipts, and viewing own shift summary." }
            );
            await db.SaveChangesAsync();
        }

        // 2. Seed single SystemSettings row (SettingId = 1)
        if (!await db.SystemSettings.AnyAsync(s => s.SettingId == 1))
        {
            db.SystemSettings.Add(new SystemSetting
            {
                SettingId = 1,
                VATRate = 15.00m,
                NearExpiryDays = 90,
                MaxCashierDiscount = 5.00m,
                ReceiptHeader = "PharmaCare Retail Pharmacy",
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        // 3. Seed demo staff accounts (Development / Demo only)
        if (!await db.Users.AnyAsync())
        {
            var roles = await db.UserRoles.ToDictionaryAsync(r => r.RoleName, r => r.RoleId);
            var defaultPass = configuration["Seed:DefaultPassword"] ?? "PharmaCare@123";

            db.Users.AddRange(
                new User
                {
                    RoleId = roles["Administrator"],
                    Username = "admin",
                    FullName = "Dawit Bekele",
                    PasswordHash = PasswordHasher.Hash(defaultPass),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    RoleId = roles["Pharmacist"],
                    Username = "pharmacist",
                    FullName = "Mekonnen Kebede",
                    PasswordHash = PasswordHasher.Hash(defaultPass),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    RoleId = roles["Cashier"],
                    Username = "cashier",
                    FullName = "Tigist Alemu",
                    PasswordHash = PasswordHasher.Hash(defaultPass),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                }
            );
            await db.SaveChangesAsync();
        }
    }
}
