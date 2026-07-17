using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Infrastructure.Identity;
using BidaPlatform.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BidaPlatform.Infrastructure.Seed;

public static class DbSeeder
{
    public static async Task SeedAsync(
        AppDbContext db,
        ILogger logger)
    {
        await db.Database.MigrateAsync();

        logger.LogInformation("Starting clean database seeding...");

        // 1. Clear existing data to prevent unique constraints or foreign key errors
        await ClearExistingDataAsync(db, logger);

        // 2. Seed default SuperAdmin user
        await SeedSuperAdminUserAsync(db, logger);

        // Get SuperAdmin ID for reference in subscription seeding
        var superAdmin = await db.Users
            .FirstOrDefaultAsync(u => u.Role == UserRole.SuperAdmin.ToString());

        if (superAdmin == null)
        {
            logger.LogError("SuperAdmin could not be found or created. Aborting seed.");
            return;
        }

        // 3. Seed Venues, Managers, Staff, Subscriptions, Tables, IoT Devices and Daily Sessions
        await SeedBulkVenuesAndSessionsAsync(db, superAdmin.Id, logger);

        logger.LogInformation("Database seeding completed successfully!");
    }

    private static async Task ClearExistingDataAsync(AppDbContext db, ILogger logger)
    {
        logger.LogInformation("Clearing existing data from tables using EF Core...");

        db.BilliardSessions.RemoveRange(db.BilliardSessions);
        db.IoTDevices.RemoveRange(db.IoTDevices);
        db.BilliardTables.RemoveRange(db.BilliardTables);
        db.AuthTokens.RemoveRange(db.AuthTokens);
        db.VenueSubscriptions.RemoveRange(db.VenueSubscriptions);
        db.WorkShifts.RemoveRange(db.WorkShifts);
        db.AiAnalysisHistory.RemoveRange(db.AiAnalysisHistory);
        await db.SaveChangesAsync();

        // Remove existing Manager and Staff users
        var nonAdminUsers = db.Users.Where(u => u.Role != UserRole.SuperAdmin.ToString());
        db.Users.RemoveRange(nonAdminUsers);
        await db.SaveChangesAsync();

        // Nullify primary manager reference on venues if any
        var venues = await db.Venues.ToListAsync();
        foreach (var v in venues)
        {
            v.PrimaryManagerId = null;
        }
        await db.SaveChangesAsync();

        // Remove all venues
        db.Venues.RemoveRange(db.Venues);
        await db.SaveChangesAsync();

        logger.LogInformation("Existing data cleared successfully.");
    }

    private static async Task SeedSuperAdminUserAsync(
        AppDbContext db,
        ILogger logger)
    {
        const string emailPlain = "superadmin@system.com";
        var encryptedEmail = EncryptionHelper.EncryptDeterministic(emailPlain);
        var exists = await db.Users.AnyAsync(u => u.Email == encryptedEmail);

        if (exists)
        {
            logger.LogInformation("SuperAdmin account already exists. Skipping seed.");
            return;
        }

        logger.LogInformation("Seeding default SuperAdmin account...");

        var superAdmin = new User
        {
            Id = Guid.NewGuid(),
            Email = encryptedEmail,
            Password = BCrypt.Net.BCrypt.HashPassword("Abcd@123"),
            FullName = EncryptionHelper.Encrypt("System Administrator"),
            Role = UserRole.SuperAdmin.ToString(),
            VenueId = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.Users.Add(superAdmin);
        await db.SaveChangesAsync();

        logger.LogInformation("SuperAdmin account created successfully.");
    }

    private static async Task SeedBulkVenuesAndSessionsAsync(
        AppDbContext db,
        Guid superAdminId,
        ILogger logger)
    {
        var random = new Random();
        var now = DateTime.UtcNow;

        // Hash password once to save CPU time (hashing is slow)
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword("Abcd@123");

        var venueNames = new[]
        {
            "CLB Bida HubSport Quận 1",
            "CLB Bida HubSport Quận 3",
            "CLB Bida HubSport Quận 5",
            "CLB Bida HubSport Quận 7",
            "CLB Bida HubSport Quận 10",
            "CLB Bida HubSport Bình Thạnh",
            "CLB Bida HubSport Phú Nhuận",
            "CLB Bida HubSport Gò Vấp",
            "CLB Bida HubSport Tân Bình",
            "CLB Bida HubSport Thủ Đức"
        };

        var addresses = new[]
        {
            "123 Nguyễn Huệ, Phường Bến Nghé, Quận 1, TP.HCM",
            "456 Lê Văn Sỹ, Phường 14, Quận 3, TP.HCM",
            "789 An Dương Vương, Phường 8, Quận 5, TP.HCM",
            "101 Nguyễn Thị Thập, Phường Tân Phong, Quận 7, TP.HCM",
            "202 Đường 3/2, Phường 12, Quận 10, TP.HCM",
            "303 Điện Biên Phủ, Phường 25, Bình Thạnh, TP.HCM",
            "404 Phan Xích Long, Phường 2, Phú Nhuận, TP.HCM",
            "505 Quang Trung, Phường 10, Gò Vấp, TP.HCM",
            "606 Cộng Hòa, Phường 13, Tân Bình, TP.HCM",
            "707 Võ Văn Ngân, Phường Linh Chiểu, Thủ Đức, TP.HCM"
        };

        var startDate = new DateTime(2026, 5, 1);
        var endDate = new DateTime(2026, 7, 20);
        var dates = new List<DateTime>();
        for (var d = startDate; d <= endDate; d = d.AddDays(1))
        {
            dates.Add(d);
        }

        var vnOffset = TimeSpan.FromHours(7);

        for (int i = 0; i < venueNames.Length; i++)
        {
            logger.LogInformation("Seeding Venue {Index}/{Total}: {Name}...", i + 1, venueNames.Length, venueNames[i]);

            // 1. Create Venue (leave PrimaryManagerId null initially to avoid circular dependency during save)
            var venueId = Guid.NewGuid();
            var venue = new Venue
            {
                Id = venueId,
                Name = venueNames[i],
                Address = addresses[i],
                Phone = $"0909{i:D6}",
                OwnerName = $"Chủ Tiệm {i + 1}",
                Status = VenueStatus.Approved,
                IsActive = true,
                PrimaryManagerId = null,
                CreatedAt = now.AddMonths(-3),
                UpdatedAt = now.AddMonths(-3)
            };
            db.Venues.Add(venue);

            // 2. Create Manager for Venue
            var managerId = Guid.NewGuid();
            var managerEmail = EncryptionHelper.EncryptDeterministic($"manager{i + 1}@hubsport.com");
            var manager = new User
            {
                Id = managerId,
                Email = managerEmail,
                Password = hashedPassword,
                FullName = EncryptionHelper.Encrypt($"Quản lý {venueNames[i]}"),
                Role = UserRole.Manager.ToString(),
                VenueId = venueId,
                IsActive = true,
                CreatedAt = now.AddMonths(-3),
                UpdatedAt = now.AddMonths(-3)
            };
            db.Users.Add(manager);

            // 3. Create Staff for Venue (3 to 5 staff)
            var staffCount = random.Next(3, 6);
            var venueUsers = new List<User> { manager };

            for (int j = 1; j <= staffCount; j++)
            {
                var staffId = Guid.NewGuid();
                var staffEmail = EncryptionHelper.EncryptDeterministic($"staff{i + 1}_{j}@hubsport.com");
                var staff = new User
                {
                    Id = staffId,
                    Email = staffEmail,
                    Password = hashedPassword,
                    FullName = EncryptionHelper.Encrypt($"Nhân viên {i + 1}_{j}"),
                    Role = UserRole.Staff.ToString(),
                    VenueId = venueId,
                    IsActive = true,
                    CreatedAt = now.AddMonths(-3),
                    UpdatedAt = now.AddMonths(-3)
                };
                db.Users.Add(staff);
                venueUsers.Add(staff);
            }

            // 4. Create Active subscription
            var subscription = new VenueSubscription
            {
                Id = Guid.NewGuid(),
                VenueId = venueId,
                Plan = SubscriptionPlan.Premium,
                Status = VenueSubscriptionStatus.Active,
                StartDate = now.AddMonths(-3),
                EndDate = now.AddMonths(9),
                AutoRenew = true,
                ApprovedBySuperAdminId = superAdminId,
                ApprovedAt = now.AddMonths(-3),
                CreatedAt = now.AddMonths(-3),
                UpdatedAt = now
            };
            db.VenueSubscriptions.Add(subscription);

            // 5. Create 10 Billiard Tables for Venue (5 Standard, 3 VIP, 2 Premium)
            var tables = new List<BilliardTable>();
            for (int t = 1; t <= 10; t++)
            {
                BilliardTableType type;
                decimal price;
                if (t <= 5)
                {
                    type = BilliardTableType.Standard;
                    price = 80000m;
                }
                else if (t <= 8)
                {
                    type = BilliardTableType.VIP;
                    price = 120000m;
                }
                else
                {
                    type = BilliardTableType.Premium;
                    price = 160000m;
                }

                var table = new BilliardTable
                {
                    Id = Guid.NewGuid(),
                    VenueId = venueId,
                    Name = $"Bàn {type} {t}",
                    Type = type,
                    PricePerHour = price,
                    Status = BilliardTableStatus.Available,
                    IsActive = true,
                    CreatedAt = now.AddMonths(-3),
                    UpdatedAt = now.AddMonths(-3)
                };
                db.BilliardTables.Add(table);
                tables.Add(table);

                // Create IoT Device for table
                var iot = new IoTDevice
                {
                    Id = Guid.NewGuid(),
                    VenueId = venueId,
                    TableId = table.Id,
                    IpAddress = $"192.168.{i + 1}.{100 + t}",
                    DeviceName = $"ESP-{table.Name}",
                    IsOnline = true,
                    CreatedAt = now.AddMonths(-3),
                    UpdatedAt = now.AddMonths(-3)
                };
                db.IoTDevices.Add(iot);
            }

            // Save Venue, Users, Tables, IoT devices
            await db.SaveChangesAsync();

            // 5.5 Update primary manager relation to avoid circular dependency
            venue.PrimaryManagerId = managerId;
            db.Venues.Update(venue);
            await db.SaveChangesAsync();

            // 6. Generate Sessions day by day for this Venue
            var sessions = new List<BilliardSession>();
            var durations = new[] { 30, 45, 60, 90, 120, 150, 180 };

            foreach (var date in dates)
            {
                // Target daily revenue: 3M - 10M VND
                var targetRevenue = random.Next(3000000, 10000001);
                var accumulatedRevenue = 0m;
                var daySessionsCount = 0;

                // Next available time in VN local time for each table on this date
                var tableAvailableTime = tables.ToDictionary(t => t.Id, t => date.AddHours(8)); // Start at 8:00 AM VN time

                while (accumulatedRevenue < targetRevenue)
                {
                    // Find tables that are still available before 11:00 PM VN time
                    var availableTables = tables
                        .Where(t => tableAvailableTime[t.Id] < date.AddHours(23))
                        .ToList();

                    if (availableTables.Count == 0)
                    {
                        // All tables fully booked up to 11 PM VN time
                        break;
                    }

                    // Pick random table
                    var table = availableTables[random.Next(availableTables.Count)];

                    // Start time is current table available time plus optional small gap (0-45 mins)
                    var gapMinutes = random.Next(0, 46);
                    var sessionStartVn = tableAvailableTime[table.Id].AddMinutes(gapMinutes);

                    // Pick random duration
                    var durationMinutes = durations[random.Next(durations.Length)];
                    var sessionEndVn = sessionStartVn.AddMinutes(durationMinutes);

                    // Cap session at 11:59 PM VN time
                    var dayEndVn = date.AddHours(23).AddMinutes(59);
                    if (sessionEndVn > dayEndVn)
                    {
                        sessionEndVn = dayEndVn;
                        durationMinutes = (int)(sessionEndVn - sessionStartVn).TotalMinutes;
                    }

                    if (durationMinutes < 15)
                    {
                        tableAvailableTime[table.Id] = dayEndVn; // Mark table as unavailable to stop infinite loop
                        continue;
                    }

                    // Calculate price
                    var price = Math.Round(table.PricePerHour * durationMinutes / 60m, 2);

                    // Pick random user to start
                    var creator = venueUsers[random.Next(venueUsers.Count)];

                    // Convert to UTC
                    var startTimeUtc = DateTime.SpecifyKind(sessionStartVn - vnOffset, DateTimeKind.Utc);
                    var endTimeUtc = DateTime.SpecifyKind(sessionEndVn - vnOffset, DateTimeKind.Utc);

                    var session = new BilliardSession
                    {
                        Id = Guid.NewGuid(),
                        VenueId = venueId,
                        TableId = table.Id,
                        StartedByUserId = creator.Id,
                        StartTime = startTimeUtc,
                        EndTime = endTimeUtc,
                        DurationMinutes = durationMinutes,
                        TotalPrice = price,
                        Status = BilliardSessionStatus.Completed,
                        Note = $"Seed daily session #{daySessionsCount + 1} for Venue {i + 1}",
                        PaymentMethod = random.Next(2) == 0 ? BilliardPaymentMethod.Cash : BilliardPaymentMethod.BankTransfer,
                        PaymentStatus = BilliardPaymentStatus.Paid,
                        CreatedAt = startTimeUtc
                    };

                    sessions.Add(session);
                    accumulatedRevenue += price;
                    daySessionsCount++;

                    // Update next available time for this table
                    tableAvailableTime[table.Id] = sessionEndVn;
                }
            }

            // Save sessions in batches for this venue to prevent memory build-up
            const int batchSize = 1000;
            for (int sIndex = 0; sIndex < sessions.Count; sIndex += batchSize)
            {
                var batch = sessions.Skip(sIndex).Take(batchSize).ToList();
                db.BilliardSessions.AddRange(batch);
                await db.SaveChangesAsync();
            }

            // Clear EF Core change tracker to free up memory
            db.ChangeTracker.Clear();

            logger.LogInformation("Completed seeding {SessionCount} sessions for Venue: {Name}.", sessions.Count, venueNames[i]);
        }
    }
}
