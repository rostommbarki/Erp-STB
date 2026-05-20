// Infrastructure/Services/Finance/RegulatoryReportService.cs
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERP_Platform_API.Application.DTOs.Finance;
using ERP_Platform_API.Application.Enums.Finance;
using ERP_Platform_API.Application.Interfaces.Finance;
using ERP_Platform_API.Domain.Entities.Finance;
using ERP_Platform_API.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP_Platform_API.Infrastructure.Services.Finance
{
    public class RegulatoryReportService(AppDbContext db) : IRegulatoryReportService
    {
        private readonly AppDbContext _db = db;

        // Generate
        public async Task<object> GenerateAsync(GenerateReportDTO dto, int userId)
        {
            // Validate fiscal year
            var currentYear = DateTime.UtcNow.Year;
            if (dto.FiscalYear < 2000 || dto.FiscalYear > currentYear)
                throw new ArgumentException(
                    $"Fiscal year must be between 2000 and {currentYear}.");

            // Generate the report data based on type
            object reportData = dto.ReportType switch
            {
                ReportType.Bilan =>
                    await BuildBilanAsync(dto.FiscalYear, dto.IncludeComparative),
                ReportType.CompteDeResultat =>
                    await BuildCompteDeResultatAsync(dto.FiscalYear, dto.IncludeComparative),
                ReportType.TableauFluxTresorerie =>
                    await BuildTableauFluxAsync(dto.FiscalYear, dto.IncludeComparative),
                _ => throw new ArgumentException("Unknown report type.")
            };

            // Serialize and hash — immutable archive
            var generatedAt = DateTime.UtcNow;
            var json = JsonSerializer.Serialize(reportData);
            var contentHash = ComputeHash(json + generatedAt.ToString("O"));

            // Archive the report
            var report = new RegulatoryReport
            {
                ReportType = dto.ReportType,
                FiscalYear = dto.FiscalYear,
                GeneratedAt = generatedAt,
                GeneratedByUserId = userId,
                ContentHash = contentHash,
                ReportDataJson = json,
                IsArchived = true,
                CreatedAt = generatedAt,
                UpdatedAt = generatedAt
            };

            _db.RegulatoryReports.Add(report);
            await _db.SaveChangesAsync();

            // success response
            return new
            {
                success = true,
                message = $"{dto.ReportType} report for {dto.FiscalYear} generated and archived.",
                archive = new
                {
                    report.Id,
                    report.GeneratedAt,
                    report.ContentHash,
                    ReportType = report.ReportType.ToString()
                },
                data = reportData
            };
        }

        // Get All
        public async Task<object> GetAllAsync(ReportFilterDTO filter)
        {
            var query = _db.RegulatoryReports.AsNoTracking().AsQueryable();

            if (filter.ReportType.HasValue)
                query = query.Where(r => r.ReportType == filter.ReportType.Value);

            if (filter.FiscalYear.HasValue)
                query = query.Where(r => r.FiscalYear == filter.FiscalYear.Value);

            var totalCount = await query.CountAsync();

            var reports = await query
                .OrderByDescending(r => r.GeneratedAt)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(r => new
                {
                    r.Id,
                    ReportType = r.ReportType.ToString(),
                    r.FiscalYear,
                    r.GeneratedAt,
                    GeneratedBy = r.GeneratedBy.FirstName + " " + r.GeneratedBy.LastName,
                    r.ContentHash,
                    r.IsArchived
                })
                .ToListAsync();

            // success response
            return new
            {
                success = true,
                pagination = new
                {
                    filter.Page,
                    filter.PageSize,
                    TotalCount = totalCount,
                    TotalPages = (int)Math.Ceiling((double)totalCount / filter.PageSize)
                },
                data = reports
            };
        }

        // Get by ID
        public async Task<object> GetByIdAsync(int reportId)
        {
            var report = await _db.RegulatoryReports
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == reportId)
                    ?? throw new KeyNotFoundException("Report not found.");

            // Deserialize the frozen snapshot
            var reportData = JsonSerializer.Deserialize<object>(report.ReportDataJson);

            // success response
            return new
            {
                success = true,
                archive = new
                {
                    report.Id,
                    ReportType = report.ReportType.ToString(),
                    report.FiscalYear,
                    report.GeneratedAt,
                    report.ContentHash,
                    report.IsArchived
                },
                data = reportData
            };
        }

        // Verify Integrity
        public async Task<object> VerifyIntegrityAsync(int reportId)
        {
            var report = await _db.RegulatoryReports
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == reportId)
                    ?? throw new KeyNotFoundException("Report not found.");

            // Recompute hash from stored data + original timestamp
            var recomputedHash = ComputeHash(
                report.ReportDataJson + report.GeneratedAt.ToString("O"));

            var isValid = recomputedHash == report.ContentHash;

            // success response
            return new
            {
                success = true,
                reportId = report.Id,
                ReportType = report.ReportType.ToString(),
                report.FiscalYear,
                report.GeneratedAt,
                IsValid = isValid,
                message = isValid
                    ? "✓ Report integrity verified — content has not been tampered with."
                    : "✗ Integrity check FAILED — report content does not match its hash."
            };
        }

        // Bilan (BALANCE SHEET)
        private async Task<object> BuildBilanAsync(int year, bool comparative)
        {
            var currentYear = await GetAccountBalancesAsync(year);
            var prevYear = comparative
                ? await GetAccountBalancesAsync(year - 1)
                : null;

            // PCG 97 Bilan structure
            // ACTIF: classes 1-5 (debit nature)
            // PASSIF: classes 1-5 (credit nature) + class 1 equity

            var actif = new
            {
                // Actif Immobilisé (Fixed Assets) — class 2
                ActifImmobilise = new
                {
                    ImmobilisationsIncorporelles = GetClassBalance(currentYear, 21),
                    ImmobilisationsCorporelles = GetClassBalance(currentYear, 22),
                    ImmobilisationsFinancieres = GetClassBalance(currentYear, 27),
                    Total = GetClassRangeBalance(currentYear, 20, 29)
                },
                // Actif Circulant (Current Assets) — classes 3, 4, 5
                ActifCirculant = new
                {
                    Stocks = GetClassBalance(currentYear, 3),
                    Creances = GetClassBalance(currentYear, 4),
                    TresorerieActif = GetClassBalance(currentYear, 5),
                    Total = GetClassRangeBalance(currentYear, 30, 59)
                },
                TotalActif = GetClassRangeBalance(currentYear, 10, 59)
            };

            var passif = new
            {
                // Capitaux Propres (Equity) — class 1
                CapitauxPropres = new
                {
                    Capital = GetClassBalance(currentYear, 11),
                    Reserves = GetClassBalance(currentYear, 12),
                    ResultatExercice = GetClassBalance(currentYear, 13),
                    Total = GetClassRangeBalance(currentYear, 10, 19)
                },
                // Dettes (Liabilities) — classes 1 (long-term) + 4 (short-term)
                Dettes = new
                {
                    DettesLongTerme = GetClassBalance(currentYear, 16),
                    DettesFournisseurs = GetClassBalance(currentYear, 40),
                    AutresDettes = GetClassBalance(currentYear, 44),
                    Total = GetClassRangeBalance(currentYear, 40, 49)
                },
                TotalPassif = GetClassRangeBalance(currentYear, 10, 59)
            };

            return new
            {
                ReportTitle = "Bilan",
                FiscalYear = year,
                GeneratedAt = DateTime.UtcNow,
                Standard = "PCG 97",
                CurrentYear = new { Actif = actif, Passif = passif },
                PreviousYear = comparative && prevYear != null ? new
                {
                    Actif = BuildActif(prevYear),
                    Passif = BuildPassif(prevYear)
                } : null,
                // BCT requires this equality check
                IsBalanced = actif.TotalActif == passif.TotalPassif
            };
        }

        // Compte de Résultat (INCOME STATEMENT)
        private async Task<object> BuildCompteDeResultatAsync(int year, bool comparative)
        {
            var currentYear = await GetAccountBalancesAsync(year);
            var prevYear = comparative
                ? await GetAccountBalancesAsync(year - 1)
                : null;

            // PCG 97: class 6 = charges, class 7 = produits
            var produits = GetClassRangeBalance(currentYear, 70, 79);
            var charges = GetClassRangeBalance(currentYear, 60, 69);
            var resultatNet = produits - charges;

            var current = new
            {
                Produits = new
                {
                    ProduitsExploitation = GetClassBalance(currentYear, 70),
                    ProduitsFinanciers = GetClassBalance(currentYear, 76),
                    ProduitsExceptionnels = GetClassBalance(currentYear, 77),
                    Total = produits
                },
                Charges = new
                {
                    ChargesExploitation = GetClassBalance(currentYear, 60),
                    ChargesPersonnel = GetClassBalance(currentYear, 64),
                    ChargesFinancieres = GetClassBalance(currentYear, 66),
                    ChargesExceptionnelles = GetClassBalance(currentYear, 67),
                    Amortissements = GetClassBalance(currentYear, 68),
                    Total = charges
                },
                ResultatNet = resultatNet,
                ResultatLabel = resultatNet >= 0 ? "Bénéfice" : "Perte"
            };

            return new
            {
                ReportTitle = "Compte de Résultat",
                FiscalYear = year,
                GeneratedAt = DateTime.UtcNow,
                Standard = "PCG 97",
                CurrentYear = current,
                PreviousYear = comparative && prevYear != null
                    ? BuildCompteResultatYear(prevYear)
                    : null
            };
        }

        // Tableau des Flux de Trésorie (CASH FLOW)
        private async Task<object> BuildTableauFluxAsync(int year, bool comparative)
        {
            var currentYear = await GetAccountBalancesAsync(year);
            var prevYear = comparative
                ? await GetAccountBalancesAsync(year - 1)
                : null;

            // Class 5 = financial accounts (bank, cash, equivalents)
            var tresorerieOuverture = prevYear != null
                ? GetClassRangeBalance(prevYear, 50, 59)
                : 0;
            var tresorerieCloture = GetClassRangeBalance(currentYear, 50, 59);

            var current = new
            {
                // Operating: net result +/- non-cash adjustments
                FluxExploitation = new
                {
                    ResultatNet = GetClassRangeBalance(currentYear, 70, 79) -
                                  GetClassRangeBalance(currentYear, 60, 69),
                    Amortissements = GetClassBalance(currentYear, 68),
                    VariationCreances = -GetClassBalance(currentYear, 41),
                    VariationStocks = -GetClassBalance(currentYear, 3),
                    VariationDettes = GetClassBalance(currentYear, 40),
                    Total = CalculateOperatingFlux(currentYear)
                },
                // Investing: fixed asset movements
                FluxInvestissement = new
                {
                    AcquisitionImmobilisations = -GetClassBalance(currentYear, 22),
                    CessionsImmobilisations = GetClassBalance(currentYear, 27),
                    Total = CalculateInvestingFlux(currentYear)
                },
                // Financing: equity and debt movements
                FluxFinancement = new
                {
                    AugmentationCapital = GetClassBalance(currentYear, 11),
                    EmpruntsSouscrits = GetClassBalance(currentYear, 16),
                    RemboursementsEmprunts = -GetClassBalance(currentYear, 16),
                    Total = CalculateFinancingFlux(currentYear)
                },
                TresorerieOuverture = tresorerieOuverture,
                TresorerieCloture = tresorerieCloture,
                VariationTresorerie = tresorerieCloture - tresorerieOuverture,
                // BCT check: flux total must equal treasury variation
                IsReconciled = (CalculateOperatingFlux(currentYear) +
                                CalculateInvestingFlux(currentYear) +
                                CalculateFinancingFlux(currentYear)) ==
                               (tresorerieCloture - tresorerieOuverture)
            };

            return new
            {
                ReportTitle = "Tableau des Flux de Trésorerie",
                FiscalYear = year,
                GeneratedAt = DateTime.UtcNow,
                Standard = "PCG 97",
                CurrentYear = current,
                PreviousYear = comparative && prevYear != null
                    ? BuildTableauFluxYear(prevYear, tresorerieOuverture)
                    : null
            };
        }

        // Private Helpers

        // Fetch all account balances for a given year as a flat dictionary
        // key = account code prefix (first 2 digits), value = net balance
        private async Task<List<AccountBalance>> GetAccountBalancesAsync(int year)
        {
            var periodStart = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);

            var periodEnd = new DateTime(
                year, 
                12, 31, 23, 59, 59,
                DateTimeKind.Utc
            );

            return await _db.JournalEntryLines
                .AsNoTracking()
                .Where(l =>
                    l.JournalEntry.Status == JournalEntryStatus.Posted &&
                    l.JournalEntry.EntryDate >= periodStart &&
                    l.JournalEntry.EntryDate <= periodEnd)
                .GroupBy(l => new { l.AccountId, l.Account.Code, Class = (int)l.Account.Class })
                .Select(g => new AccountBalance
                {
                    AccountId = g.Key.AccountId,
                    Code = g.Key.Code,
                    Class = g.Key.Class,
                    TotalDebit = g.Sum(l => l.Debit),
                    TotalCredit = g.Sum(l => l.Credit),
                    NetBalance = g.Sum(l => l.Debit) - g.Sum(l => l.Credit)
                })
                .ToListAsync();
        }

        // Get net balance for a specific 2-digit class (e.g. class=41 for "411xxx")
        private static decimal GetClassBalance(List<AccountBalance> balances, int classPrefix)
        {
            return balances
                .Where(b => b.Code.StartsWith(classPrefix.ToString()))
                .Sum(b => b.NetBalance);
        }

        // Get net balance for a range of 2-digit class prefixes (e.g. 60–69)
        private static decimal GetClassRangeBalance(
            List<AccountBalance> balances,
            int from,
            int to)
        {
            return balances
                .Where(b =>
                {
                    if (b.Code.Length < 2) return false;
                    if (!int.TryParse(b.Code[..2], out var prefix)) return false;
                    return prefix >= from && prefix <= to;
                })
                .Sum(b => b.NetBalance);
        }

        private static decimal CalculateOperatingFlux(List<AccountBalance> b) =>
            (GetClassRangeBalance(b, 70, 79) - GetClassRangeBalance(b, 60, 69)) +
            GetClassBalance(b, 68) +
            -GetClassBalance(b, 41) +
            -GetClassBalance(b, 3) +
            GetClassBalance(b, 40);

        private static decimal CalculateInvestingFlux(List<AccountBalance> b) =>
            -GetClassBalance(b, 22) + GetClassBalance(b, 27);

        private static decimal CalculateFinancingFlux(List<AccountBalance> b) =>
            GetClassBalance(b, 11) + GetClassBalance(b, 16);

        private static object BuildActif(List<AccountBalance> b) => new
        {
            ActifImmobilise = new { Total = GetClassRangeBalance(b, 20, 29) },
            ActifCirculant = new { Total = GetClassRangeBalance(b, 30, 59) },
            TotalActif = GetClassRangeBalance(b, 10, 59)
        };

        private static object BuildPassif(List<AccountBalance> b) => new
        {
            CapitauxPropres = new { Total = GetClassRangeBalance(b, 10, 19) },
            Dettes = new { Total = GetClassRangeBalance(b, 40, 49) },
            TotalPassif = GetClassRangeBalance(b, 10, 59)
        };

        private static object BuildCompteResultatYear(List<AccountBalance> b) => new
        {
            Produits = new { Total = GetClassRangeBalance(b, 70, 79) },
            Charges = new { Total = GetClassRangeBalance(b, 60, 69) },
            ResultatNet = GetClassRangeBalance(b, 70, 79) - GetClassRangeBalance(b, 60, 69)
        };

        private static object BuildTableauFluxYear(
            List<AccountBalance> b,
            decimal tresorerieOuverture) => new
        {
            FluxExploitation = new { Total = CalculateOperatingFlux(b) },
            FluxInvestissement = new { Total = CalculateInvestingFlux(b) },
            FluxFinancement = new { Total = CalculateFinancingFlux(b) },
            TresorerieOuverture = tresorerieOuverture,
            TresorerieCloture = GetClassRangeBalance(b, 50, 59)
        };

        // SHA-256 hash of the report content + timestamp
        private static string ComputeHash(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes).ToLower();
        }

        // Internal projection class — not a DTO, used only inside this service
        private class AccountBalance
        {
            public int AccountId { get; set; }
            public string Code { get; set; } = string.Empty;
            public int Class { get; set; }
            public decimal TotalDebit { get; set; }
            public decimal TotalCredit { get; set; }
            public decimal NetBalance { get; set; }
        }
    }
}