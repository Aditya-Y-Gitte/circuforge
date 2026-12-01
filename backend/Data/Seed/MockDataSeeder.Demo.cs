using System.Security.Cryptography;
using backend.Enums;
using backend.Models.Compliance;
using backend.Models.Exchange;
using backend.Models.Government;
using backend.Models.Identity;
using backend.Models.Industries;
using backend.Models.Masters;
using backend.Models.Marketplace;
using backend.Models.Notifications;
using backend.Models.Registration;
using backend.Models.Transactions;
using backend.Models.Waste;
using backend.Modules.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace backend.Data.Seed;

public static partial class MockDataSeeder
{
    private static async Task<DemoIdentity> SeedDemoIdentityAsync(
        ApplicationDbContext dbContext,
        SeedData seedData,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var industryRole = await GetOrCreateAsync(
            dbContext.Roles,
            role => role.Name == AuthRoles.IndustryAdmin,
            () => new Role(),
            role =>
            {
                role.Name = AuthRoles.IndustryAdmin;
                role.DisplayName = "Demo Industry Administrator";
                role.Description = "Demo access for a sample industry.";
                role.IsActive = true;
            },
            now,
            cancellationToken);
        var superAdminRole = await GetOrCreateAsync(
            dbContext.Roles,
            role => role.Name == AuthRoles.SuperAdmin,
            () => new Role(),
            role =>
            {
                role.Name = AuthRoles.SuperAdmin;
                role.DisplayName = "Demo Super Admin";
                role.Description = "Demo platform administration access.";
                role.IsActive = true;
            },
            now,
            cancellationToken);
        var governmentRole = await GetOrCreateAsync(
            dbContext.Roles,
            role => role.Name == AuthRoles.GovernmentUser,
            () => new Role(),
            role =>
            {
                role.Name = AuthRoles.GovernmentUser;
                role.DisplayName = "Demo Government User";
                role.Description = "Demo access for government oversight.";
                role.IsActive = true;
            },
            now,
            cancellationToken);

        var passwordHasher = new PasswordHasher<User>();
        var credentials = new List<SeededAccountCredential>();
        var superAdminEmail = "demo.admin@circuforge.example.invalid";
        var superAdminPassword = DemoPasswordGenerator.Generate();
        credentials.Add(new SeededAccountCredential(
            superAdminEmail,
            superAdminPassword));
        var superAdmin = await GetOrCreateAsync(
            dbContext.Users,
            user => user.Email == superAdminEmail,
            () => new User(),
            user =>
            {
                user.IndustryId = null;
                user.FirstName = "Demo";
                user.LastName = "Super Admin";
                user.Email = superAdminEmail;
                user.IsActive = true;
                user.EmailVerified = true;
                user.FailedLoginAttempts = 0;
                user.LockoutEnd = null;
                user.LastFailedLoginAt = null;
                user.PasswordHash =
                    passwordHasher.HashPassword(user, superAdminPassword);
            },
            now,
            cancellationToken);
        await SeedUserRoleAsync(
            dbContext,
            superAdmin,
            superAdminRole,
            null,
            now,
            cancellationToken);

        var governmentEmail = "demo.government@circuforge.example.invalid";
        var governmentPassword = DemoPasswordGenerator.Generate();
        credentials.Add(new SeededAccountCredential(
            governmentEmail,
            governmentPassword));
        var governmentUser = await GetOrCreateAsync(
            dbContext.Users,
            user => user.Email == governmentEmail,
            () => new User(),
            user =>
            {
                user.IndustryId = null;
                user.FirstName = "Demo";
                user.LastName = "Government User";
                user.Email = governmentEmail;
                user.IsActive = true;
                user.EmailVerified = true;
                user.FailedLoginAttempts = 0;
                user.LockoutEnd = null;
                user.LastFailedLoginAt = null;
                user.PasswordHash =
                    passwordHasher.HashPassword(user, governmentPassword);
            },
            now,
            cancellationToken);
        await SeedUserRoleAsync(
            dbContext,
            governmentUser,
            governmentRole,
            superAdmin.Id,
            now,
            cancellationToken);

        var industryUsers = new Dictionary<string, User>(
            StringComparer.Ordinal);
        foreach (var industrySeed in IndustrySeeds)
        {
            var industry = seedData.Industries[industrySeed.RegistrationCode];
            var email = GetIndustryDemoEmail(industrySeed);
            var password = DemoPasswordGenerator.Generate();
            credentials.Add(new SeededAccountCredential(email, password));
            var user = await GetOrCreateAsync(
                dbContext.Users,
                candidate => candidate.Email == email,
                () => new User(),
                candidate =>
                {
                    candidate.IndustryId = industry.Id;
                    candidate.FirstName = "Demo";
                    candidate.LastName = $"{industrySeed.SectorName} Admin";
                    candidate.Email = email;
                    candidate.IsActive = true;
                    candidate.EmailVerified = true;
                    candidate.FailedLoginAttempts = 0;
                    candidate.LockoutEnd = null;
                    candidate.LastFailedLoginAt = null;
                    candidate.PasswordHash =
                        passwordHasher.HashPassword(candidate, password);
                },
                now,
                cancellationToken);

            await SeedUserRoleAsync(
                dbContext,
                user,
                industryRole,
                superAdmin.Id,
                now,
                cancellationToken);
            industryUsers[industrySeed.RegistrationCode] = user;
        }

        return new DemoIdentity(governmentUser, industryUsers, credentials);
    }

    private static async Task SeedUserRoleAsync(
        ApplicationDbContext dbContext,
        User user,
        Role role,
        Guid? assignedByUserId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await GetOrCreateAsync(
            dbContext.UserRoles,
            assignment =>
                assignment.UserId == user.Id &&
                assignment.RoleId == role.Id,
            () => new UserRole(),
            assignment =>
            {
                assignment.UserId = user.Id;
                assignment.RoleId = role.Id;
                assignment.AssignedByUserId = assignedByUserId;
                assignment.AssignedAt = now;
            },
            now,
            cancellationToken);
    }

    private static string GetIndustryDemoEmail(IndustrySeed seed) =>
        $"demo.{seed.SectorName.ToLowerInvariant()}@circuforge.example.invalid";

    private static async Task SeedDemoBusinessDataAsync(
        ApplicationDbContext dbContext,
        SeedData seedData,
        DemoIdentity identity,
        DateTime now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        await SeedIndustryDocumentsAndMaterialsAsync(
            dbContext,
            seedData,
            now,
            today,
            cancellationToken);
        await SeedMarketplaceActivityAsync(
            dbContext,
            seedData,
            identity,
            now,
            cancellationToken);
        await SeedExchangeAndTransactionAsync(
            dbContext,
            seedData,
            identity,
            now,
            today,
            cancellationToken);
        await SeedComplianceAndGovernmentAsync(
            dbContext,
            seedData,
            identity,
            now,
            today,
            cancellationToken);
        await SeedNotificationsAsync(
            dbContext,
            identity,
            now,
            cancellationToken);
        await SeedRegistrationWorkflowAsync(
            dbContext,
            seedData,
            identity,
            now,
            today,
            cancellationToken);
    }

    private static async Task SeedIndustryDocumentsAndMaterialsAsync(
        ApplicationDbContext dbContext,
        SeedData seedData,
        DateTime now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        foreach (var industrySeed in IndustrySeeds)
        {
            var industry = seedData.Industries[industrySeed.RegistrationCode];
            var documentName = "Demo company registration certificate";
            await GetOrCreateAsync(
                dbContext.IndustryDocuments,
                document =>
                    document.IndustryId == industry.Id &&
                    document.DocumentName == documentName,
                () => new IndustryDocument(),
                document =>
                {
                    document.IndustryId = industry.Id;
                    document.DocumentName = documentName;
                    document.DocumentType = "Registration";
                    document.FileUrl =
                        $"demo-only/industry/{industrySeed.RegistrationCode}/registration-certificate.pdf";
                    document.FileType = "PDF";
                    document.FileSize = 128000;
                    document.ExpiryDate = today.AddYears(1);
                    document.Status = "Valid";
                },
                now,
                cancellationToken);

            foreach (var wasteSeed in industrySeed.WasteItems)
            {
                var inventory = seedData.Inventories[
                    GetSeedKey(industrySeed.RegistrationCode, wasteSeed.Name)];
                await GetOrCreateAsync(
                    dbContext.MaterialPassports,
                    passport => passport.WasteInventoryId == inventory.Id,
                    () => new MaterialPassport(),
                    passport =>
                    {
                        passport.WasteInventoryId = inventory.Id;
                        passport.SourceProcess =
                            $"{industrySeed.SectorName} manufacturing";
                        passport.Composition = GetMaterialComposition(wasteSeed.Name);
                        passport.PurityPercentage = 92;
                        passport.MoisturePercentage = 6;
                        passport.CarbonFootprint = 185;
                        passport.EnvironmentalImpact =
                            "Illustrative material passport data for demonstration.";
                        passport.RecommendedUseCases =
                            wasteSeed.Description;
                        passport.HandlingInstructions =
                            "Use suitable protective equipment and follow site handling procedures.";
                        passport.StorageRequirements =
                            "Store in a dry, designated, covered yard.";
                        passport.Remarks = "Synthetic demo data; not a laboratory result.";
                    },
                    now,
                    cancellationToken);

                var certificateNumber =
                    $"DEMO-WC-{industrySeed.RegistrationCode}-{ToCode(wasteSeed.Name)}";
                await GetOrCreateAsync(
                    dbContext.WasteCertificates,
                    certificate => certificate.CertificateNumber == certificateNumber,
                    () => new WasteCertificate(),
                    certificate =>
                    {
                        certificate.WasteInventoryId = inventory.Id;
                        certificate.CertificateName = "Sample material analysis";
                        certificate.CertificateNumber = certificateNumber;
                        certificate.CertificateType = "Lab Report";
                        certificate.LaboratoryName = "Circuforge Demo Laboratory";
                        certificate.IssueDate = today.AddDays(-30);
                        certificate.ExpiryDate = today.AddDays(335);
                        certificate.FileUrl =
                            $"demo-only/waste/{industrySeed.RegistrationCode}/{ToCode(wasteSeed.Name)}-analysis.pdf";
                        certificate.FileType = "PDF";
                        certificate.Status = "Valid";
                        certificate.IsBuyerVisible = true;
                        certificate.Remarks =
                            "Synthetic demo record; no laboratory testing was performed.";
                    },
                    now,
                    cancellationToken);
            }
        }
    }

    private static string GetMaterialComposition(string materialName) =>
        materialName switch
        {
            "Bagasse" => "Cellulose-rich fibrous biomass",
            "Press Mud" => "Organic filter cake with mineral residue",
            "Paper Sludge" => "Recovered cellulose fibre and mineral filler",
            "Paper Trim" => "Clean cellulose fibre",
            "Blast Furnace Slag" => "Calcium, silica, and alumina-rich mineral material",
            "Mill Scale" => "Iron oxides",
            "Cement Kiln Dust" => "Calcium and silica-rich kiln particulate",
            "Concrete Debris" => "Crushed cementitious aggregate",
            _ => "Synthetic sample composition"
        };

    private static async Task SeedMarketplaceActivityAsync(
        ApplicationDbContext dbContext,
        SeedData seedData,
        DemoIdentity identity,
        DateTime now,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < IndustrySeeds.Length; index++)
        {
            var sellerSeed = IndustrySeeds[index];
            var buyerSeed = IndustrySeeds[(index + 1) % IndustrySeeds.Length];
            var buyerUser = identity.IndustryUsers[buyerSeed.RegistrationCode];
            var sellerWaste = sellerSeed.WasteItems[0];
            var listing = seedData.Listings[
                GetSeedKey(sellerSeed.RegistrationCode, sellerWaste.Name)];
            var buyerListing = seedData.Listings[
                GetSeedKey(buyerSeed.RegistrationCode, buyerSeed.WasteItems[0].Name)];

            await GetOrCreateAsync(
                dbContext.FavoriteListings,
                favorite =>
                    favorite.UserId == buyerUser.Id &&
                    favorite.MarketplaceListingId == listing.Id,
                () => new FavoriteListing(),
                favorite =>
                {
                    favorite.UserId = buyerUser.Id;
                    favorite.MarketplaceListingId = listing.Id;
                    favorite.FavoritedAt = now.AddDays(-2);
                },
                now,
                cancellationToken);

            await GetOrCreateAsync(
                dbContext.MarketplaceInquiries,
                candidate =>
                    candidate.MarketplaceListingId == buyerListing.Id &&
                    candidate.UserId == identity.IndustryUsers[
                        sellerSeed.RegistrationCode].Id,
                () => new MarketplaceInquiry(),
                candidate =>
                {
                    candidate.MarketplaceListingId = buyerListing.Id;
                    candidate.UserId =
                        identity.IndustryUsers[sellerSeed.RegistrationCode].Id;
                    candidate.CompanyName = sellerSeed.CompanyName;
                    candidate.Message =
                        "Please share current quality details and available delivery dates.";
                    candidate.RequestedQuantity = 50;
                    candidate.OfferedPricePerUnit =
                        buyerSeed.WasteItems[0].PricePerTonne * 0.95m;
                    candidate.Status = "Open";
                    candidate.InquiryDate = now.AddDays(-1);
                },
                now,
                cancellationToken);
            buyerListing.TotalInquiries = Math.Max(
                buyerListing.TotalInquiries,
                1);
        }

        foreach (var industrySeed in IndustrySeeds)
        {
            var user = identity.IndustryUsers[industrySeed.RegistrationCode];
            foreach (var wasteSeed in industrySeed.WasteItems)
            {
                var listing = seedData.Listings[
                    GetSeedKey(industrySeed.RegistrationCode, wasteSeed.Name)];
                await GetOrCreateAsync(
                    dbContext.MarketplaceViews,
                    view =>
                        view.MarketplaceListingId == listing.Id &&
                        view.UserId == user.Id &&
                        view.UserAgent == "Circuforge Demo Browser",
                    () => new MarketplaceView(),
                    view =>
                    {
                        view.MarketplaceListingId = listing.Id;
                        view.UserId = user.Id;
                        view.IpAddress = "192.0.2.10";
                        view.UserAgent = "Circuforge Demo Browser";
                        view.Source = "Recommendation";
                        view.ViewedAt = now.AddHours(-2);
                    },
                    now,
                    cancellationToken);
            }
        }
    }

    private static async Task SeedExchangeAndTransactionAsync(
        ApplicationDbContext dbContext,
        SeedData seedData,
        DemoIdentity identity,
        DateTime now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var routes = new[]
        {
            new ExchangeRoute("STL", "Blast Furnace Slag", "CEM", 94, 143),
            new ExchangeRoute("SUG", "Bagasse", "PAP", 88, 212),
            new ExchangeRoute("PAP", "Paper Trim", "STL", 82, 189),
            new ExchangeRoute("CEM", "Cement Kiln Dust", "SUG", 85, 276)
        };

        ExchangeMatch? acceptedMatch = null;
        ExchangeProposal? acceptedProposal = null;
        foreach (var route in routes)
        {
            var listing = seedData.Listings[
                GetSeedKey(route.SellerCode, route.MaterialName)];
            var seller = seedData.Industries[route.SellerCode];
            var buyer = seedData.Industries[route.BuyerCode];
            var isNegotiated = route.SellerCode is "STL" or "SUG";
            var match = await GetOrCreateAsync(
                dbContext.ExchangeMatches,
                candidate =>
                    candidate.MarketplaceListingId == listing.Id &&
                    candidate.TargetIndustryId == buyer.Id,
                () => new ExchangeMatch(),
                candidate =>
                {
                    candidate.MarketplaceListingId = listing.Id;
                    candidate.TargetIndustryId = buyer.Id;
                    candidate.CompatibilityScore = route.Score;
                    candidate.DistanceKm = route.DistanceKm;
                    candidate.EstimatedTransportCost = 18000;
                    candidate.EstimatedCarbonReduction = 420;
                    candidate.RecommendationReason =
                        "Material type, receiving-sector use, and regional proximity are compatible.";
                    candidate.MatchConfidence = "High";
                    candidate.Status = isNegotiated ? "Proposed" : "Suggested";
                },
                now,
                cancellationToken);

            if (!isNegotiated)
            {
                continue;
            }

            var proposalStatus = route.SellerCode == "STL"
                ? "Accepted"
                : "Pending";
            var proposal = await GetOrCreateAsync(
                dbContext.ExchangeProposals,
                candidate =>
                    candidate.ExchangeMatchId == match.Id &&
                    candidate.SellerIndustryId == seller.Id &&
                    candidate.BuyerIndustryId == buyer.Id,
                () => new ExchangeProposal(),
                candidate =>
                {
                    candidate.ExchangeMatchId = match.Id;
                    candidate.SellerIndustryId = seller.Id;
                    candidate.BuyerIndustryId = buyer.Id;
                    candidate.ProposedQuantity =
                        route.SellerCode == "STL" ? 500 : 100;
                    candidate.ProposedPricePerUnit = listing.PricePerUnit;
                    candidate.ProposedTotalAmount =
                        candidate.ProposedQuantity *
                        candidate.ProposedPricePerUnit;
                    candidate.ProposedDeliveryDate = today.AddDays(7);
                    candidate.PaymentTerms = "Net 30";
                    candidate.TransportResponsibility = "Seller Arranged";
                    candidate.Notes =
                        "Sample proposal for demonstrating exchange negotiation.";
                    candidate.Status = proposalStatus;
                    candidate.ExpiryDate = today.AddDays(30);
                    candidate.CreatedByUserId =
                        identity.IndustryUsers[route.SellerCode].Id;
                },
                now,
                cancellationToken);

            if (route.SellerCode == "STL")
            {
                acceptedMatch = match;
                acceptedProposal = proposal;
            }
        }

        if (acceptedMatch is null || acceptedProposal is null)
        {
            throw new InvalidOperationException(
                "The seeded accepted proposal was not created.");
        }

        acceptedMatch.Status = "Proposed";
        var agreement = await GetOrCreateAsync(
            dbContext.ExchangeAgreements,
            candidate => candidate.ExchangeProposalId == acceptedProposal.Id,
            () => new ExchangeAgreement(),
            candidate =>
            {
                candidate.ExchangeProposalId = acceptedProposal.Id;
                candidate.AgreementNumber = "DEMO-AGR-STL-CEM-001";
                candidate.EffectiveDate = today.AddDays(-2);
                candidate.ExpiryDate = today.AddDays(28);
                candidate.ApprovedQuantity = 500;
                candidate.ApprovedPricePerUnit =
                    acceptedProposal.ProposedPricePerUnit;
                candidate.ContractValue =
                    candidate.ApprovedQuantity *
                    candidate.ApprovedPricePerUnit;
                candidate.AgreementDocumentUrl =
                    "demo-only/agreements/DEMO-AGR-STL-CEM-001.pdf";
                candidate.Status = "Active";
                candidate.Remarks = "Synthetic demo agreement.";
            },
            now,
            cancellationToken);

        var inventory = seedData.Inventories[
            GetSeedKey("STL", "Blast Furnace Slag")];
        var transactionQuantity = 250m;
        var transaction = await GetOrCreateAsync(
            dbContext.Transactions,
            candidate => candidate.TransactionNumber == "DEMO-TXN-STL-CEM-001",
            () => new Transaction(),
            candidate =>
            {
                candidate.ExchangeAgreementId = agreement.Id;
                candidate.TransactionNumber = "DEMO-TXN-STL-CEM-001";
                candidate.SellerIndustryId = seedData.Industries["STL"].Id;
                candidate.BuyerIndustryId = seedData.Industries["CEM"].Id;
                candidate.Quantity = transactionQuantity;
                candidate.InventoryReserved = true;
                candidate.PricePerUnit = agreement.ApprovedPricePerUnit;
                candidate.TotalAmount =
                    candidate.Quantity * candidate.PricePerUnit;
                candidate.DeliveryDate = today.AddDays(7);
                candidate.PaymentTerms = acceptedProposal.PaymentTerms;
                candidate.TransportResponsibility =
                    acceptedProposal.TransportResponsibility;
                candidate.Status = TransactionStatus.InTransit;
                candidate.Remarks =
                    "Synthetic in-transit transaction for demo workflows.";
                candidate.CreatedByUserId =
                    identity.IndustryUsers["STL"].Id;
            },
            now,
            cancellationToken);

        inventory.ReservedQuantity = transactionQuantity;
        inventory.AvailableQuantity =
            inventory.Quantity - transactionQuantity;
        inventory.Status = WasteInventoryStatuses.Available;
        var transactionListing = seedData.Listings[
            GetSeedKey("STL", "Blast Furnace Slag")];
        transactionListing.ReservedQuantity = transactionQuantity;

        var paidAmount = transaction.TotalAmount * 0.3m;
        await GetOrCreateAsync(
            dbContext.Payments,
            payment => payment.PaymentReference == "DEMO-PAY-STL-CEM-ADVANCE",
            () => new Payment(),
            payment =>
            {
                payment.TransactionId = transaction.Id;
                payment.PaymentReference = "DEMO-PAY-STL-CEM-ADVANCE";
                payment.Amount = paidAmount;
                payment.PaymentDate = now.AddDays(-1);
                payment.PaymentMethod = "BankTransfer";
                payment.PaymentType = "Advance";
                payment.Status = PaymentStatus.Paid;
                payment.Remarks = "Synthetic demo advance payment.";
            },
            now,
            cancellationToken);
        await GetOrCreateAsync(
            dbContext.Payments,
            payment => payment.PaymentReference == "DEMO-PAY-STL-CEM-BALANCE",
            () => new Payment(),
            payment =>
            {
                payment.TransactionId = transaction.Id;
                payment.PaymentReference = "DEMO-PAY-STL-CEM-BALANCE";
                payment.Amount = transaction.TotalAmount - paidAmount;
                payment.PaymentDate = now;
                payment.PaymentMethod = "BankTransfer";
                payment.PaymentType = "Final";
                payment.Status = PaymentStatus.Pending;
                payment.Remarks = "Synthetic demo balance payment, not yet paid.";
            },
            now,
            cancellationToken);

        await GetOrCreateAsync(
            dbContext.Shipments,
            shipment => shipment.ShipmentNumber == "DEMO-SHP-STL-CEM-001",
            () => new Shipment(),
            shipment =>
            {
                shipment.TransactionId = transaction.Id;
                shipment.ShipmentNumber = "DEMO-SHP-STL-CEM-001";
                shipment.TransporterName = "Demo Regional Logistics";
                shipment.VehicleNumber = "MH-00-DEMO";
                shipment.DriverName = "Demo Driver";
                shipment.DriverPhone = "+91-200-555-0199";
                shipment.Quantity = transactionQuantity;
                shipment.DispatchDateTime = now.AddDays(-1);
                shipment.EstimatedArrival = now.AddDays(4);
                shipment.ActualArrival = null;
                shipment.CurrentLocation = "En route to Chandrapur";
                shipment.Status = ShipmentStatus.InTransit;
                shipment.TrackingUrl = null;
                shipment.Remarks = "Synthetic shipment tracking record.";
            },
            now,
            cancellationToken);

        await SeedTransactionDocumentAsync(
            dbContext,
            transaction,
            "DEMO-DOC-STL-CEM-INVOICE",
            "Commercial invoice",
            "Invoice",
            now,
            cancellationToken);
        await SeedTransactionDocumentAsync(
            dbContext,
            transaction,
            "DEMO-DOC-STL-CEM-CHALLAN",
            "Delivery challan",
            "Delivery",
            now,
            cancellationToken);
    }

    private static async Task SeedTransactionDocumentAsync(
        ApplicationDbContext dbContext,
        Transaction transaction,
        string documentNumber,
        string documentName,
        string documentType,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await GetOrCreateAsync(
            dbContext.TransactionDocuments,
            document => document.DocumentNumber == documentNumber,
            () => new TransactionDocument(),
            document =>
            {
                document.TransactionId = transaction.Id;
                document.DocumentNumber = documentNumber;
                document.DocumentName = documentName;
                document.DocumentType = documentType;
                document.FileUrl = $"demo-only/transactions/{documentNumber}.pdf";
                document.FileType = "PDF";
                document.FileSize = 90000;
                document.IssueDate = DateOnly.FromDateTime(now);
                document.ExpiryDate = null;
                document.Status = "Uploaded";
                document.Remarks = "Metadata only; no document file is included.";
            },
            now,
            cancellationToken);
    }

    private static async Task SeedComplianceAndGovernmentAsync(
        ApplicationDbContext dbContext,
        SeedData seedData,
        DemoIdentity identity,
        DateTime now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        foreach (var industrySeed in IndustrySeeds)
        {
            var industry = seedData.Industries[industrySeed.RegistrationCode];
            var certificateNumber =
                $"DEMO-ENV-{industrySeed.RegistrationCode}-001";
            await GetOrCreateAsync(
                dbContext.ComplianceCertificates,
                certificate => certificate.CertificateNumber == certificateNumber,
                () => new ComplianceCertificate(),
                certificate =>
                {
                    certificate.IndustryId = industry.Id;
                    certificate.CertificateNumber = certificateNumber;
                    certificate.CertificateName = "Consent to Operate";
                    certificate.IssuingAuthority =
                        "Maharashtra Pollution Control Board (demo)";
                    certificate.CertificateType = "Environmental";
                    certificate.IssueDate = today.AddMonths(-6);
                    certificate.ExpiryDate = today.AddMonths(6);
                    certificate.FileUrl =
                        $"demo-only/compliance/{industrySeed.RegistrationCode}/consent-to-operate.pdf";
                    certificate.FileType = "PDF";
                    certificate.Status = "Valid";
                    certificate.RenewalReminderDays = 30;
                    certificate.Remarks =
                        "Synthetic certificate record for demonstration only.";
                },
                now,
                cancellationToken);
        }

        var submissions = new Dictionary<string, ComplianceSubmission>(
            StringComparer.Ordinal);
        for (var index = 0; index < IndustrySeeds.Length; index++)
        {
            var industrySeed = IndustrySeeds[index];
            var industry = seedData.Industries[industrySeed.RegistrationCode];
            var submissionNumber =
                $"DEMO-SUB-{industrySeed.RegistrationCode}-001";
            var status = index switch
            {
                0 => "Approved",
                1 => "ReturnedForCorrection",
                _ => "Submitted"
            };
            var submission = await GetOrCreateAsync(
                dbContext.ComplianceSubmissions,
                candidate => candidate.SubmissionNumber == submissionNumber,
                () => new ComplianceSubmission(),
                candidate =>
                {
                    candidate.IndustryId = industry.Id;
                    candidate.SubmissionNumber = submissionNumber;
                    candidate.SubmissionTitle =
                        $"{industrySeed.SectorName} annual environmental return";
                    candidate.SubmissionType = "Environmental";
                    candidate.ReportingPeriodStart =
                        new DateOnly(today.Year - 1, 1, 1);
                    candidate.ReportingPeriodEnd =
                        new DateOnly(today.Year - 1, 12, 31);
                    candidate.FileUrl =
                        $"demo-only/compliance/{industrySeed.RegistrationCode}/annual-return.pdf";
                    candidate.SubmittedAt = now.AddDays(-10);
                    candidate.Status = status;
                    candidate.Remarks =
                        "Synthetic compliance submission for demo workflows.";
                },
                now,
                cancellationToken);
            submissions[industrySeed.RegistrationCode] = submission;
        }

        await SeedComplianceReviewAsync(
            dbContext,
            submissions["SUG"],
            identity.GovernmentUser,
            "Approved",
            "Submission reviewed and approved for the demo scenario.",
            now.AddDays(-5),
            now,
            cancellationToken);
        var correctiveReview = await SeedComplianceReviewAsync(
            dbContext,
            submissions["PAP"],
            identity.GovernmentUser,
            "CorrectiveActionRequired",
            "Add supporting records for water-reuse measurements.",
            now.AddDays(-2),
            now,
            cancellationToken);
        await GetOrCreateAsync(
            dbContext.CorrectiveActions,
            action => action.ActionNumber == "DEMO-CA-PAP-001",
            () => new CorrectiveAction(),
            action =>
            {
                action.ComplianceReviewId = correctiveReview.Id;
                action.ActionNumber = "DEMO-CA-PAP-001";
                action.Title = "Attach water-reuse evidence";
                action.Description =
                    "Upload supporting records for the reported water-reuse figures.";
                action.DueDate = today.AddDays(21);
                action.ResolvedDate = null;
                action.Status = "Open";
                action.Severity = "Major";
                action.ResolutionNotes = null;
                action.EvidenceFileUrl = null;
            },
            now,
            cancellationToken);

        var noticeMessage =
            "DEMO: Provide supporting records for the open water-reuse corrective action.";
        var notice = await dbContext.ComplianceNotices
            .FirstOrDefaultAsync(
                candidate => candidate.NoticeMessage == noticeMessage,
                cancellationToken);
        if (notice is null)
        {
            notice = new ComplianceNotice
            {
                Id = Guid.NewGuid(),
                NoticeMessage = noticeMessage
            };
            await dbContext.ComplianceNotices.AddAsync(
                notice,
                cancellationToken);
        }

        notice.IndustryId = seedData.Industries["PAP"].Id;
        notice.IssuedByUserId = identity.GovernmentUser.Id;
        notice.Status = "Issued";
        notice.IssuedOn = now.AddDays(-1);
        notice.ResolvedOn = null;

        const string reportName = "Circuforge Demo Circular Economy Report";
        var report = await dbContext.GeneratedReports
            .FirstOrDefaultAsync(
                candidate => candidate.ReportName == reportName,
                cancellationToken);
        if (report is null)
        {
            report = new GeneratedReport { Id = Guid.NewGuid() };
            await dbContext.GeneratedReports.AddAsync(
                report,
                cancellationToken);
        }

        report.ReportName = reportName;
        report.ReportType = "CircularEconomySummary";
        report.ReportingPeriod = today.Year.ToString();
        report.State = "Maharashtra";
        report.Sector = "All demo sectors";
        report.FilePath = "demo-only/reports/circular-economy-summary.pdf";
        report.Format = "PDF";
        report.GeneratedBy = identity.GovernmentUser.Id;
        report.GeneratedOn = now;
    }

    private static async Task<ComplianceReview> SeedComplianceReviewAsync(
        ApplicationDbContext dbContext,
        ComplianceSubmission submission,
        User governmentUser,
        string reviewStatus,
        string comments,
        DateTime reviewDate,
        DateTime now,
        CancellationToken cancellationToken)
    {
        return await GetOrCreateAsync(
            dbContext.ComplianceReviews,
            review =>
                review.ComplianceSubmissionId == submission.Id &&
                review.ReviewStatus == reviewStatus,
            () => new ComplianceReview(),
            review =>
            {
                review.ComplianceSubmissionId = submission.Id;
                review.ReviewerUserId = governmentUser.Id;
                review.ReviewDate = reviewDate;
                review.ReviewStatus = reviewStatus;
                review.Comments = comments;
                review.RiskLevel = reviewStatus == "Approved" ? "Low" : "Medium";
            },
            now,
            cancellationToken);
    }

    private static async Task SeedNotificationsAsync(
        ApplicationDbContext dbContext,
        DemoIdentity identity,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var recipients = new List<(string Code, User User)>
        {
            ("GOV", identity.GovernmentUser)
        };
        recipients.AddRange(IndustrySeeds.Select(seed =>
            (seed.RegistrationCode, identity.IndustryUsers[seed.RegistrationCode])));

        foreach (var recipient in recipients)
        {
            var isGovernment = recipient.Code == "GOV";
            var notificationNumber = $"DEMO-NOT-{recipient.Code}-001";
            await GetOrCreateAsync(
                dbContext.Notifications,
                notification => notification.NotificationNumber == notificationNumber,
                () => new Notification(),
                notification =>
                {
                    notification.UserId = recipient.User.Id;
                    notification.NotificationNumber = notificationNumber;
                    notification.Category = isGovernment ? "Compliance" : "Exchange";
                    notification.Title = isGovernment
                        ? "Demo compliance item needs attention"
                        : "New circular exchange opportunity";
                    notification.Message = isGovernment
                        ? "A sample paper-sector corrective action is open."
                        : "A compatible by-product exchange is available in the demo marketplace.";
                    notification.Severity = isGovernment
                        ? NotificationSeverity.Warning
                        : NotificationSeverity.Info;
                    notification.Priority = isGovernment ? "High" : "Normal";
                    notification.IsRead = false;
                    notification.ReadAt = null;
                    notification.IsArchived = false;
                    notification.ReferenceId = null;
                    notification.ReferenceType = null;
                    notification.ActionUrl = isGovernment
                        ? "/government/compliance"
                        : "/industry/exchange";
                    notification.IsExpired = false;
                    notification.ExpiresAt = now.AddDays(30);
                    notification.Channel = "InApp";
                },
                now,
                cancellationToken);

            foreach (var category in new[]
                     {
                         "Marketplace",
                         "Exchange",
                         "Transaction",
                         "Compliance"
                     })
            {
                await GetOrCreateAsync(
                    dbContext.NotificationPreferences,
                    preference =>
                        preference.UserId == recipient.User.Id &&
                        preference.NotificationType == category,
                    () => new NotificationPreference(),
                    preference =>
                    {
                        preference.UserId = recipient.User.Id;
                        preference.NotificationType = category;
                        preference.InAppEnabled = true;
                        preference.EmailEnabled = false;
                        preference.SmsEnabled = false;
                        preference.PushEnabled = false;
                        preference.TeamsEnabled = false;
                        preference.MinimumPriority = "Normal";
                        preference.IsEnabled = true;
                    },
                    now,
                    cancellationToken);
            }
        }
    }

    private static async Task SeedRegistrationWorkflowAsync(
        ApplicationDbContext dbContext,
        SeedData seedData,
        DemoIdentity identity,
        DateTime now,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var applicationSeeds = new[]
        {
            new RegistrationSeed("PAP", RegistrationApplicationStatuses.UnderReview),
            new RegistrationSeed(
                "CEM",
                RegistrationApplicationStatuses.MoreInformationRequired)
        };

        foreach (var applicationSeed in applicationSeeds)
        {
            var industrySeed = IndustrySeeds.Single(
                seed => seed.RegistrationCode == applicationSeed.IndustryCode);
            var sector = seedData.Sectors[applicationSeed.IndustryCode];
            var applicationReference =
                $"DEMO-REG-{applicationSeed.IndustryCode}-001";
            var application = await GetOrCreateAsync(
                dbContext.RegistrationApplications,
                candidate => candidate.ApplicationReference == applicationReference,
                () => new RegistrationApplication
                {
                    TrackingSecretHash = CreateTrackingSecretHash()
                },
                candidate =>
                {
                    candidate.ApplicationReference = applicationReference;
                    candidate.Status = applicationSeed.Status;
                    candidate.CompanyName =
                        $"Demo Applicant {industrySeed.SectorName} Materials Ltd";
                    candidate.GSTIN =
                        $"DEMO-REG-GST-{applicationSeed.IndustryCode}";
                    candidate.CIN =
                        $"DEMO-REG-CIN-{applicationSeed.IndustryCode}";
                    candidate.Email =
                        $"registration.{industrySeed.SectorName.ToLowerInvariant()}@circuforge.example.invalid";
                    candidate.Phone = "+91-200-555-0188";
                    candidate.Website = "https://example.invalid";
                    candidate.RegisteredAddress =
                        $"{industrySeed.City}, Maharashtra, India";
                    candidate.FoundedYear = 2018;
                    candidate.EmployeeCount = 85;
                    candidate.SectorId = sector.Id;
                    candidate.PrimaryPlantName =
                        $"Demo {industrySeed.SectorName} Applicant Facility";
                    candidate.PrimaryPlantCode =
                        $"DEMO-REG-{applicationSeed.IndustryCode}-PLT";
                    candidate.PrimaryPlantType = "Manufacturing Plant";
                    candidate.PrimaryPlantAddress =
                        $"{industrySeed.City}, Maharashtra, India";
                    candidate.PrimaryPlantAnnualCapacity = 50000;
                    candidate.PrimaryPlantEmployeeCount = 45;
                    candidate.PrimaryContactName =
                        $"Demo {industrySeed.SectorName} Applicant";
                    candidate.PrimaryContactDesignation = "Operations Manager";
                    candidate.PrimaryContactEmail = candidate.Email;
                    candidate.PrimaryContactPhone = candidate.Phone;
                    candidate.ApprovedIndustryId = null;
                    candidate.ReviewStartedAt = now.AddDays(-2);
                    candidate.DecisionAt = null;
                    candidate.ApplicantPasswordHash = null;
                },
                now,
                cancellationToken);

            await SeedRegistrationStatusAsync(
                dbContext,
                application,
                null,
                RegistrationApplicationStatuses.Submitted,
                null,
                now.AddDays(-5),
                identity.GovernmentUser.Id,
                now,
                cancellationToken);
            await SeedRegistrationStatusAsync(
                dbContext,
                application,
                RegistrationApplicationStatuses.Submitted,
                RegistrationApplicationStatuses.UnderReview,
                null,
                now.AddDays(-2),
                identity.GovernmentUser.Id,
                now,
                cancellationToken);
            if (applicationSeed.Status ==
                RegistrationApplicationStatuses.MoreInformationRequired)
            {
                await SeedRegistrationStatusAsync(
                    dbContext,
                    application,
                    RegistrationApplicationStatuses.UnderReview,
                    RegistrationApplicationStatuses.MoreInformationRequired,
                    "Please provide the missing process-flow attachment.",
                    now.AddDays(-1),
                    identity.GovernmentUser.Id,
                    now,
                    cancellationToken);
                await GetOrCreateAsync(
                    dbContext.RegistrationInformationRequests,
                    request =>
                        request.RegistrationApplicationId == application.Id &&
                        request.RequestDetails ==
                            "Please provide the missing process-flow attachment.",
                    () => new RegistrationInformationRequest(),
                    request =>
                    {
                        request.RegistrationApplicationId = application.Id;
                        request.RequestDetails =
                            "Please provide the missing process-flow attachment.";
                        request.Status = "OPEN";
                        request.ApplicantResponse = null;
                        request.RespondedAt = null;
                        request.RequestedByUserId = identity.GovernmentUser.Id;
                    },
                    now,
                    cancellationToken);
            }

            var documentName = "Demo applicant company registration";
            await GetOrCreateAsync(
                dbContext.RegistrationApplicationDocuments,
                document =>
                    document.RegistrationApplicationId == application.Id &&
                    document.DocumentName == documentName,
                () => new RegistrationApplicationDocument(),
                document =>
                {
                    document.RegistrationApplicationId = application.Id;
                    document.DocumentName = documentName;
                    document.DocumentType = "CompanyRegistration";
                    document.StorageKey =
                        $"demo-only/registration/{applicationReference}/company-registration.pdf";
                    document.OriginalFileName = "company-registration-demo.pdf";
                    document.ContentType = "application/pdf";
                    document.FileSize = 115000;
                    document.Status =
                        RegistrationApplicationDocumentStatuses.Accepted;
                    document.ApplicantVisibleRemarks =
                        "Synthetic document metadata; no uploaded file is included.";
                    document.ReviewedByUserId = identity.GovernmentUser.Id;
                    document.ReviewedAt = now.AddDays(-2);
                    document.ReplacesDocumentId = null;
                },
                now,
                cancellationToken);

            if (applicationSeed.Status ==
                RegistrationApplicationStatuses.MoreInformationRequired)
            {
                var pendingDocumentName = "Demo applicant process flow";
                await GetOrCreateAsync(
                    dbContext.RegistrationApplicationDocuments,
                    document =>
                        document.RegistrationApplicationId == application.Id &&
                        document.DocumentName == pendingDocumentName,
                    () => new RegistrationApplicationDocument(),
                    document =>
                    {
                        document.RegistrationApplicationId = application.Id;
                        document.DocumentName = pendingDocumentName;
                        document.DocumentType = "ProcessFlow";
                        document.StorageKey =
                            $"demo-only/registration/{applicationReference}/process-flow.pdf";
                        document.OriginalFileName = "process-flow-demo.pdf";
                        document.ContentType = "application/pdf";
                        document.FileSize = 68000;
                        document.Status =
                            RegistrationApplicationDocumentStatuses.PendingReview;
                        document.ApplicantVisibleRemarks =
                            "Synthetic document metadata; no uploaded file is included.";
                        document.ReviewedByUserId = null;
                        document.ReviewedAt = null;
                        document.ReplacesDocumentId = null;
                    },
                    now,
                    cancellationToken);
            }
        }
    }

    private static async Task SeedRegistrationStatusAsync(
        ApplicationDbContext dbContext,
        RegistrationApplication application,
        string? previousStatus,
        string newStatus,
        string? remarks,
        DateTime createdAt,
        Guid reviewerUserId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await GetOrCreateAsync(
            dbContext.RegistrationApplicationStatusHistory,
            history =>
                history.RegistrationApplicationId == application.Id &&
                history.NewStatus == newStatus,
            () => new RegistrationApplicationStatusHistory(),
            history =>
            {
                history.RegistrationApplicationId = application.Id;
                history.PreviousStatus = previousStatus;
                history.NewStatus = newStatus;
                history.ApplicantVisibleRemarks = remarks;
                history.ChangedByUserId = newStatus ==
                    RegistrationApplicationStatuses.Submitted
                    ? null
                    : reviewerUserId;
                history.CreatedAt = createdAt;
            },
            now,
            cancellationToken);
    }

    private static string CreateTrackingSecretHash()
    {
        var trackingSecret = RandomNumberGenerator.GetBytes(32);
        return Convert.ToHexString(SHA256.HashData(trackingSecret));
    }

    private sealed class SeedData
    {
        public Dictionary<string, Sector> Sectors { get; } =
            new(StringComparer.Ordinal);
        public Dictionary<string, WasteCategory> WasteCategories { get; } =
            new(StringComparer.Ordinal);
        public Dictionary<string, List<Guid>> WasteCategoryIds { get; } =
            new(StringComparer.Ordinal);
        public Dictionary<string, Industry> Industries { get; } =
            new(StringComparer.Ordinal);
        public Dictionary<string, WasteInventory> Inventories { get; } =
            new(StringComparer.Ordinal);
        public Dictionary<string, MarketplaceListing> Listings { get; } =
            new(StringComparer.Ordinal);
    }

    private sealed record DemoIdentity(
        User GovernmentUser,
        Dictionary<string, User> IndustryUsers,
        IReadOnlyList<SeededAccountCredential> Credentials);

    private sealed record ExchangeRoute(
        string SellerCode,
        string MaterialName,
        string BuyerCode,
        decimal Score,
        decimal DistanceKm);

    private sealed record RegistrationSeed(
        string IndustryCode,
        string Status);
}
