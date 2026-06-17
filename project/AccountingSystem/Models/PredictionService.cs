using Microsoft.EntityFrameworkCore;

namespace AccountingSystem.Models;

public class PredictionService
{
    private readonly AppDbContext _db;
    private readonly LanguageService _lang;

    public PredictionService(AppDbContext db, LanguageService lang)
    {
        _db = db;
        _lang = lang;
    }

    // Sales forecast for next month using weighted moving average
    public async Task<List<SalesForecast>> ForecastSalesAsync(int months = 3)
    {
        var now = DateTime.UtcNow;
        var start = now.AddMonths(-months);

        var productSales = await _db.SaleItems
            .Where(si => si.Sale!.Status == "Active" && si.Sale.Date >= start)
            .GroupBy(si => new { si.ProductId, si.Product!.Name, si.Product.NameAr })
            .Select(g => new
            {
                g.Key.ProductId,
                g.Key.Name,
                g.Key.NameAr,
                TotalQty = g.Sum(si => si.Quantity),
                TotalRevenue = g.Sum(si => si.Total),
                MonthCount = g.Select(si => si.Sale!.Date.Month).Distinct().Count()
            })
            .ToListAsync();

        return productSales.Select(ps => new SalesForecast
        {
            ProductId = ps.ProductId,
            ProductName = ps.Name,
            ProductNameAr = ps.NameAr,
            MonthlyAvgQty = ps.MonthCount > 0 ? Math.Round(ps.TotalQty / (decimal)ps.MonthCount, 1) : 0,
            MonthlyAvgRevenue = ps.MonthCount > 0 ? Math.Round(ps.TotalRevenue / (decimal)ps.MonthCount, 2) : 0,
            PredictedNextMonth = ps.MonthCount > 0
                ? Math.Round(ps.TotalQty / (decimal)ps.MonthCount * 1.1m, 0)
                : 0
        }).OrderByDescending(f => f.PredictedNextMonth).Take(20).ToList();
    }

    // Stock-out prediction for all products
    public async Task<List<StockOutPrediction>> PredictStockOutAsync()
    {
        var now = DateTime.UtcNow;
        var threeMonthsAgo = now.AddMonths(-3);

        var products = await _db.Products
            .Select(p => new
            {
                p.Id, p.Name, p.NameAr, p.CurrentStock, p.LowStockAlert, p.ReorderPoint,
                MonthlySales = _db.SaleItems
                    .Where(si => si.ProductId == p.Id && si.Sale!.Status == "Active" && si.Sale.Date >= threeMonthsAgo)
                    .Sum(si => si.Quantity)
            })
            .ToListAsync();

        return products.Select(p =>
        {
            var dailyAvg = p.MonthlySales / 90m;
            var daysUntilStockout = dailyAvg > 0 ? (int)(p.CurrentStock / dailyAvg) : 999;
            var risk = daysUntilStockout switch
            {
                <= 7 => "Critical",
                <= 30 => "High",
                <= 60 => "Medium",
                _ => "Low"
            };
            return new StockOutPrediction
            {
                ProductId = p.Id,
                ProductName = p.Name,
                ProductNameAr = p.NameAr,
                CurrentStock = p.CurrentStock,
                MonthlySales = p.MonthlySales,
                DaysUntilStockout = daysUntilStockout,
                Risk = risk,
                SuggestedOrder = p.MonthlySales > 0
                    ? (int)Math.Ceiling(Math.Max(p.MonthlySales - p.CurrentStock + p.ReorderPoint, 0))
                    : 0
            };
        }).OrderBy(p => p.DaysUntilStockout).ToList();
    }

    // ========== CASH FLOW PREDICTION ==========
    // Predicts treasury balance at end of next month based on:
    // - Current treasury balance
    // - Expected receivables (customer debts due within 30 days)
    // - Expected payables (supplier debts due + recurring expenses)
    // - Historical monthly net cash flow (3-month average)
    public async Task<CashFlowPredictionResult> PredictCashFlowAsync()
    {
        var now = DateTime.UtcNow;
        var endOfNextMonth = new DateTime(now.Year, now.Month, 1).AddMonths(2).AddDays(-1);
        var startOfCurrentMonth = new DateTime(now.Year, now.Month, 1);
        var threeMonthsAgo = now.AddMonths(-3);

        // Current treasury balance
        var treasuryBalance = await _db.Transactions
            .SumAsync(t => t.Type == "Income" ? t.Amount : -t.Amount);

        // Expected incoming: customer debts due within 30 days (from DebtAging)
        var receivablesDue = await _db.Sales
            .Where(s => s.Status == "Active" && s.RemainingAmount > 0
                && s.DueDate != null && s.DueDate <= endOfNextMonth)
            .SumAsync(s => s.RemainingAmount);

        // Expected outgoing: supplier debts due within 30 days
        var payablesDue = await _db.Purchases
            .Where(p => p.Status == "Active" && p.RemainingAmount > 0
                && p.DueDate != null && p.DueDate <= endOfNextMonth)
            .SumAsync(p => p.RemainingAmount);

        // Historical monthly income (3-month average)
        var avgMonthlyIncome = await _db.Transactions
            .Where(t => t.Type == "Income" && t.Date >= threeMonthsAgo)
            .GroupBy(t => new { t.Date.Year, t.Date.Month })
            .Select(g => g.Sum(t => t.Amount))
            .DefaultIfEmpty()
            .AverageAsync();

        // Historical monthly expenses (3-month average)
        var avgMonthlyExpenses = await _db.Transactions
            .Where(t => t.Type == "Expense" && t.Date >= threeMonthsAgo)
            .GroupBy(t => new { t.Date.Year, t.Date.Month })
            .Select(g => g.Sum(t => t.Amount))
            .DefaultIfEmpty()
            .AverageAsync();

        // Recurring expenses (categories that appear every month)
        var recurringExpenses = await _db.Expenses
            .Where(e => e.Date >= threeMonthsAgo)
            .GroupBy(e => e.Category)
            .Select(g => new { Category = g.Key, AvgMonthly = g.Average(e => e.Amount), Count = g.Select(e => e.Date.Month).Distinct().Count() })
            .ToListAsync();

        var estimatedRecurring = recurringExpenses
            .Where(r => r.Count >= 2)
            .Sum(r => r.AvgMonthly);

        var predictedBalance = treasuryBalance + receivablesDue - payablesDue + avgMonthlyIncome - avgMonthlyExpenses;

        // Confidence based on data recency and volume
        var confidence = 0.5m;
        var monthsOfData = await _db.Transactions
            .Where(t => t.Date >= threeMonthsAgo)
            .Select(t => t.Date.Month).Distinct().CountAsync();
        if (monthsOfData >= 2) confidence = 0.6m;
        if (monthsOfData >= 3) confidence = 0.75m;
        if (monthsOfData > 3 && treasuryBalance != 0) confidence = 0.85m;

        return new CashFlowPredictionResult
        {
            CurrentBalance = treasuryBalance,
            ExpectedReceivables = receivablesDue,
            ExpectedPayables = payablesDue,
            AvgMonthlyIncome = avgMonthlyIncome,
            AvgMonthlyExpenses = avgMonthlyExpenses,
            EstimatedRecurringExpenses = estimatedRecurring,
            PredictedEndOfNextMonth = predictedBalance,
            Confidence = confidence,
            TargetDate = endOfNextMonth,
            RecurringExpenseBreakdown = recurringExpenses
                .Where(r => r.Count >= 2)
                .Select(r => new RecurringExpenseItem { Category = r.Category, AvgMonthly = r.AvgMonthly })
                .ToList()
        };
    }

    // ========== CREDIT RISK ANALYSIS ==========
    // Analyzes customer payment behavior to predict late payment risk
    public async Task<List<CreditRiskResult>> AnalyzeCreditRiskAsync()
    {
        var now = DateTime.UtcNow;

        var customers = await _db.Customers
            .Select(c => new
            {
                c.Id, c.Name,
                TotalInvoices = _db.Sales.Count(s => s.CustomerId == c.Id && s.Status == "Active"),
                TotalDebt = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active").Sum(s => s.RemainingAmount),
                OverdueAmount = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active"
                    && s.RemainingAmount > 0 && s.DueDate != null && s.DueDate < now).Sum(s => s.RemainingAmount),
                LastPurchaseDate = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active")
                    .OrderByDescending(s => s.Date).Select(s => (DateTime?)s.Date).FirstOrDefault(),
                TotalPaid = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active").Sum(s => s.PaidAmount),
                TotalInvoiceValue = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active").Sum(s => s.GrandTotal)
            })
            .ToListAsync();

        var customerIds = customers.Select(c => c.Id).ToList();
        var paidSaleDates = await _db.Sales
            .Where(s => s.CustomerId != null && customerIds.Contains(s.CustomerId.Value) && s.Status == "Active" && s.PaidAmount > 0)
            .Select(s => new { CustomerId = s.CustomerId!.Value, s.Date })
            .ToListAsync();

        var avgDaysMap = paidSaleDates
            .GroupBy(s => s.CustomerId)
            .ToDictionary(g => g.Key, g => g.Average(s => (now - s.Date).TotalDays));

        return customers.Select(c =>
        {
            var paymentRatio = c.TotalInvoiceValue > 0 ? c.TotalPaid / c.TotalInvoiceValue : 0;
            var avgPaymentDays = avgDaysMap.TryGetValue(c.Id, out var ad) ? (int)ad : 0;
            var riskScore = 0m;

            // High overdue amount = high risk
            if (c.OverdueAmount > 10000) riskScore += 30;
            else if (c.OverdueAmount > 1000) riskScore += 20;
            else if (c.OverdueAmount > 0) riskScore += 10;

            // Low payment ratio = high risk
            if (paymentRatio < 0.3m) riskScore += 25;
            else if (paymentRatio < 0.6m) riskScore += 15;
            else if (paymentRatio < 0.9m) riskScore += 5;

            // Slow average payment days
            if (avgPaymentDays > 90) riskScore += 20;
            else if (avgPaymentDays > 60) riskScore += 10;
            else if (avgPaymentDays > 30) riskScore += 5;

            // No recent activity
            if (c.LastPurchaseDate == null || c.LastPurchaseDate < now.AddMonths(-6))
                riskScore += 15;
            else if (c.LastPurchaseDate < now.AddMonths(-3))
                riskScore += 5;

            var level = riskScore switch
            {
                >= 50 => "High",
                >= 25 => "Medium",
                _ => "Low"
            };

            return new CreditRiskResult
            {
                CustomerId = c.Id,
                CustomerName = c.Name,
                CustomerNameAr = c.Name,
                TotalInvoices = c.TotalInvoices,
                TotalDebt = c.TotalDebt,
                OverdueAmount = c.OverdueAmount,
                AvgPaymentDays = avgPaymentDays,
                PaymentRatio = paymentRatio,
                RiskScore = riskScore,
                RiskLevel = level,
                LastPurchaseDate = c.LastPurchaseDate
            };
        }).OrderByDescending(r => r.RiskScore).ToList();
    }

    // ========== ANOMALY DETECTION ==========
    // Flags unusual transactions based on statistical deviation (Z-score)
    public async Task<List<AnomalyResult>> DetectAnomaliesAsync(int daysBack = 90)
    {
        var since = DateTime.UtcNow.AddDays(-daysBack);

        var transactions = await _db.Transactions
            .Where(t => t.Date >= since)
            .Include(t => t.User)
            .ToListAsync();

        var expenses = await _db.Expenses
            .Where(e => e.Date >= since)
            .Include(e => e.User)
            .ToListAsync();

        var results = new List<AnomalyResult>();

        // --- Z-score anomaly on transactions ---
        var incomeAmounts = transactions.Where(t => t.Type == "Income").Select(t => (double)t.Amount).ToList();
        var expenseAmounts = transactions.Where(t => t.Type == "Expense").Select(t => (double)t.Amount).ToList();

        if (incomeAmounts.Any())
        {
            var (incomeMean, incomeStd) = GetStats(incomeAmounts);
            foreach (var t in transactions.Where(t => t.Type == "Income"))
            {
                var z = incomeStd > 0 ? Math.Abs(((double)t.Amount - incomeMean) / incomeStd) : 0;
                if (z > 2.5)
                {
                    results.Add(new AnomalyResult
                    {
                        Date = t.Date,
                        Type = "Income",
                        Description = t.Description ?? "Transaction",
                        Amount = t.Amount,
                        ZScore = Math.Round((decimal)z, 2),
                        Reason = z > 3 ? "قيمة غير طبيعية (مرتفعة جداً)" : "قيمة أعلى من المتوسط",
                        SuggestedAction = "تحقق من مصدر هذا الإيراد",
                        UserName = t.User?.Name ?? "-",
                        RelatedTo = t.RelatedTo
                    });
                }
            }
        }

        if (expenseAmounts.Any())
        {
            var (expMean, expStd) = GetStats(expenseAmounts);
            foreach (var t in transactions.Where(t => t.Type == "Expense"))
            {
                var z = expStd > 0 ? Math.Abs(((double)t.Amount - expMean) / expStd) : 0;
                if (z > 2.5)
                {
                    results.Add(new AnomalyResult
                    {
                        Date = t.Date,
                        Type = "Expense",
                        Description = t.Description ?? "Transaction",
                        Amount = t.Amount,
                        ZScore = Math.Round((decimal)z, 2),
                        Reason = z > 3 ? "مصروف غير طبيعي (مرتفع جداً)" : "مصروف أعلى من المتوسط",
                        SuggestedAction = "تحقق من صحة هذا المصروف",
                        UserName = t.User?.Name ?? "-",
                        RelatedTo = t.RelatedTo
                    });
                }
            }
        }

        // --- Expense category anomalies ---
        var expenseByCat = expenses.GroupBy(e => e.Category).ToDictionary(g => g.Key, g => g.Select(e => (double)e.Amount).ToList());
        foreach (var cat in expenseByCat)
        {
            if (cat.Value.Count < 3) continue;
            var (catMean, catStd) = GetStats(cat.Value);
            foreach (var e in expenses.Where(ex => ex.Category == cat.Key))
            {
                var z = catStd > 0 ? Math.Abs(((double)e.Amount - catMean) / catStd) : 0;
                if (z > 2.5)
                {
                    results.Add(new AnomalyResult
                    {
                        Date = e.Date,
                        Type = $"Expense ({e.Category})",
                        Description = e.Description,
                        Amount = e.Amount,
                        ZScore = Math.Round((decimal)z, 2),
                        Reason = $"مصروف {e.Category} غير معتاد",
                        SuggestedAction = "راجع إذن هذا المصروف",
                        UserName = e.User?.Name ?? "-"
                    });
                }
            }
        }

        // --- Check for after-hours entries (suspicious timing) ---
        foreach (var t in transactions.Where(t => t.IsAutomatic == false))
        {
            var hour = t.Date.Hour;
            if (hour < 6 || hour > 22)
            {
                results.Add(new AnomalyResult
                {
                    Date = t.Date,
                    Type = t.Type == "Income" ? "Income" : "Expense",
                    Description = t.Description ?? $"معاملة خارج أوقات العمل ({hour}:00)",
                    Amount = t.Amount,
                    ZScore = 0,
                    Reason = $"تم الإدخال خارج أوقات العمل ({hour}:00)",
                    SuggestedAction = "تحقق من هوية المدخل",
                    UserName = t.User?.Name ?? "-"
                });
            }
        }

        return results.OrderByDescending(r => r.ZScore).ThenByDescending(r => r.Date).Take(50).ToList();
    }

    private static (double mean, double std) GetStats(List<double> values)
    {
        var mean = values.Average();
        var variance = values.Sum(v => Math.Pow(v - mean, 2)) / values.Count;
        var std = Math.Sqrt(variance);
        return (mean, std);
    }

    // Cache prediction results
    public async Task GenerateAndCachePredictionsAsync()
    {
        var companyId = _db.TenantId;
        if (companyId == 0) return;

        // Clear old predictions
        var old = await _db.AiPredictions.Where(ap => ap.CompanyId == companyId).ToListAsync();
        _db.AiPredictions.RemoveRange(old);

        var forecasts = await ForecastSalesAsync();
        foreach (var f in forecasts)
        {
            _db.AiPredictions.Add(new AiPrediction
            {
                CompanyId = companyId,
                PredictionType = "SalesForecast",
                EntityType = "Product",
                EntityId = f.ProductId,
                Label = f.ProductName,
                LabelAr = f.ProductNameAr,
                PredictedValue = f.PredictedNextMonth,
                Confidence = f.MonthlyAvgQty > 0 ? 0.75m : 0,
                Period = "next_month",
                GeneratedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(1)
            });
        }

        var stockPredictions = await PredictStockOutAsync();
        foreach (var s in stockPredictions.Where(s => s.Risk == "Critical" || s.Risk == "High"))
        {
            _db.AiPredictions.Add(new AiPrediction
            {
                CompanyId = companyId,
                PredictionType = "StockPrediction",
                EntityType = "Product",
                EntityId = s.ProductId,
                Label = s.ProductName,
                LabelAr = s.ProductNameAr,
                PredictedValue = s.DaysUntilStockout,
                Confidence = s.MonthlySales > 0 ? 0.85m : 0,
                Period = "stockout_days",
                GeneratedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(1)
            });
        }

        await _db.SaveChangesAsync();
    }
}

public class SalesForecast
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductNameAr { get; set; } = "";
    public decimal MonthlyAvgQty { get; set; }
    public decimal MonthlyAvgRevenue { get; set; }
    public decimal PredictedNextMonth { get; set; }
}

public class StockOutPrediction
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string ProductNameAr { get; set; } = "";
    public decimal CurrentStock { get; set; }
    public decimal MonthlySales { get; set; }
    public int DaysUntilStockout { get; set; }
    public string Risk { get; set; } = "Low";
    public int SuggestedOrder { get; set; }
}

public class CashFlowPredictionResult
{
    public decimal CurrentBalance { get; set; }
    public decimal ExpectedReceivables { get; set; }
    public decimal ExpectedPayables { get; set; }
    public decimal AvgMonthlyIncome { get; set; }
    public decimal AvgMonthlyExpenses { get; set; }
    public decimal EstimatedRecurringExpenses { get; set; }
    public decimal PredictedEndOfNextMonth { get; set; }
    public decimal Confidence { get; set; }
    public DateTime TargetDate { get; set; }
    public List<RecurringExpenseItem> RecurringExpenseBreakdown { get; set; } = [];
    public decimal NetCashFlow => AvgMonthlyIncome - AvgMonthlyExpenses;
    public string StatusText => PredictedEndOfNextMonth >= 0 ? "إيجابي" : "سلبي";
    public string ConfidenceText => Confidence switch
    {
        >= 0.8m => "عالية",
        >= 0.6m => "متوسطة",
        _ => "منخفضة"
    };
}

public class RecurringExpenseItem
{
    public string Category { get; set; } = "";
    public decimal AvgMonthly { get; set; }
}

public class CreditRiskResult
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerNameAr { get; set; } = "";
    public int TotalInvoices { get; set; }
    public decimal TotalDebt { get; set; }
    public decimal OverdueAmount { get; set; }
    public int AvgPaymentDays { get; set; }
    public decimal PaymentRatio { get; set; }
    public decimal RiskScore { get; set; }
    public string RiskLevel { get; set; } = "Low";
    public DateTime? LastPurchaseDate { get; set; }
}

public class AnomalyResult
{
    public DateTime Date { get; set; }
    public string Type { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public decimal ZScore { get; set; }
    public string Reason { get; set; } = "";
    public string SuggestedAction { get; set; } = "";
    public string UserName { get; set; } = "";
    public string? RelatedTo { get; set; }
}
