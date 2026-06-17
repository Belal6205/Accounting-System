using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AccountingSystem.Models;
using ClosedXML.Excel;

namespace AccountingSystem.Controllers;

public class ReportsController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public ReportsController(AppDbContext db, AuthHelper auth, LanguageService lang)
    {
        _db = db;
        _auth = auth;
        _lang = lang;
    }

    public IActionResult Index()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        return View();
    }

    public IActionResult ProfitLoss(DateTime? startDate, DateTime? endDate)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.StartDate = startDate;
        ViewBag.EndDate = endDate;

        var salesQuery = _db.Sales.Where(s => s.Status == "Active");
        var saleItemsQuery = _db.SaleItems.Where(si => si.Sale!.Status == "Active");
        var expensesQuery = _db.Expenses.AsQueryable();

        if (startDate != null)
        {
            salesQuery = salesQuery.Where(s => s.Date >= startDate.Value);
            saleItemsQuery = saleItemsQuery.Where(si => si.Sale!.Date >= startDate.Value);
            expensesQuery = expensesQuery.Where(e => e.Date >= startDate.Value);
        }
        if (endDate != null)
        {
            salesQuery = salesQuery.Where(s => s.Date <= endDate.Value);
            saleItemsQuery = saleItemsQuery.Where(si => si.Sale!.Date <= endDate.Value);
            expensesQuery = expensesQuery.Where(e => e.Date <= endDate.Value);
        }

        var salesTotal = salesQuery.Sum(s => s.GrandTotal);
        var salesCost = saleItemsQuery.Sum(si => si.Product!.CostPrice * si.Quantity);
        var grossProfit = salesTotal - salesCost;

        // Operating expenses
        var totalExpenses = expensesQuery.Sum(e => e.Amount);
        var expensesByCategory = expensesQuery
            .GroupBy(e => e.Category)
            .Select(g => new { Category = g.Key, Total = g.Sum(e => e.Amount) })
            .ToList();

        var netProfit = grossProfit - totalExpenses;

        // Product profitability
        var productProfits = _db.Products
            .Select(p => new {
                Product = p,
                Profit = (p.SellingPrice - p.CostPrice),
                ProfitPercent = p.CostPrice > 0 ? ((p.SellingPrice - p.CostPrice) / p.CostPrice * 100) : 0,
                TotalSold = saleItemsQuery.Where(si => si.ProductId == p.Id).Sum(si => si.Quantity),
                TotalRevenue = saleItemsQuery.Where(si => si.ProductId == p.Id).Sum(si => si.Total)
            })
            .OrderByDescending(p => p.Profit)
            .ToList();

        ViewBag.TotalSales = salesTotal;
        ViewBag.TotalCost = salesCost;
        ViewBag.GrossProfit = grossProfit;
        ViewBag.TotalExpenses = totalExpenses;
        ViewBag.ExpensesByCategory = expensesByCategory;
        ViewBag.NetProfit = netProfit;
        ViewBag.ProductProfits = productProfits;

        return View();
    }

    public IActionResult ExportExcel(string type)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add("Report");

        ws.Cell(1, 1).Value = "Report";
        ws.Cell(1, 1).Style.Font.Bold = true;

        int row = 3;

        switch (type)
        {
            case "products":
                ws.Cell(2, 1).Value = "Name";
                ws.Cell(2, 2).Value = "Barcode";
                ws.Cell(2, 3).Value = "Selling Price";
                ws.Cell(2, 4).Value = "Cost Price";
                ws.Cell(2, 5).Value = "Stock";
                foreach (var p in _db.Products.ToList())
                {
                    ws.Cell(row, 1).Value = p.Name;
                    ws.Cell(row, 2).Value = p.Barcode;
                    ws.Cell(row, 3).Value = (double)p.SellingPrice;
                    ws.Cell(row, 4).Value = (double)p.CostPrice;
                    ws.Cell(row, 5).Value = (double)p.CurrentStock;
                    row++;
                }
                break;
            case "customers":
                ws.Cell(2, 1).Value = "Name";
                ws.Cell(2, 2).Value = "Phone";
                ws.Cell(2, 3).Value = "Email";
                ws.Cell(2, 4).Value = "Total Purchases";
                foreach (var c in _db.Customers.ToList())
                {
                    ws.Cell(row, 1).Value = c.Name;
                    ws.Cell(row, 2).Value = c.Phone;
                    ws.Cell(row, 3).Value = c.Email;
                    ws.Cell(row, 4).Value = (double)c.TotalPurchases;
                    row++;
                }
                break;
            case "suppliers":
                ws.Cell(2, 1).Value = "Name";
                ws.Cell(2, 2).Value = "Phone";
                ws.Cell(2, 3).Value = "Email";
                ws.Cell(2, 4).Value = "Total Sales";
                foreach (var s in _db.Suppliers.ToList())
                {
                    ws.Cell(row, 1).Value = s.Name;
                    ws.Cell(row, 2).Value = s.Phone;
                    ws.Cell(row, 3).Value = s.Email;
                    ws.Cell(row, 4).Value = (double)s.TotalSales;
                    row++;
                }
                break;
            case "sales":
                ws.Cell(2, 1).Value = "Invoice#";
                ws.Cell(2, 2).Value = "Customer";
                ws.Cell(2, 3).Value = "Date";
                ws.Cell(2, 4).Value = "Total";
                ws.Cell(2, 5).Value = "Status";
                foreach (var s in _db.Sales.Include(x => x.Customer).ToList())
                {
                    ws.Cell(row, 1).Value = s.InvoiceNumber;
                    ws.Cell(row, 2).Value = s.Customer?.Name ?? "-";
                    ws.Cell(row, 3).Value = s.Date.ToString("yyyy-MM-dd");
                    ws.Cell(row, 4).Value = (double)s.GrandTotal;
                    ws.Cell(row, 5).Value = s.Status;
                    row++;
                }
                break;
            case "profit":
                ws.Cell(2, 1).Value = "Product";
                ws.Cell(2, 2).Value = "Selling Price";
                ws.Cell(2, 3).Value = "Cost Price";
                ws.Cell(2, 4).Value = "Profit";
                ws.Cell(2, 5).Value = "Profit %";
                foreach (var p in _db.Products.ToList())
                {
                    ws.Cell(row, 1).Value = p.Name;
                    ws.Cell(row, 2).Value = (double)p.SellingPrice;
                    ws.Cell(row, 3).Value = (double)p.CostPrice;
                    ws.Cell(row, 4).Value = (double)(p.SellingPrice - p.CostPrice);
                    ws.Cell(row, 5).Value = p.CostPrice > 0 ? (double)((p.SellingPrice - p.CostPrice) / p.CostPrice * 100) : 0;
                    row++;
                }
                break;
            case "expenses":
                ws.Cell(2, 1).Value = "Date";
                ws.Cell(2, 2).Value = "Category";
                ws.Cell(2, 3).Value = "Description";
                ws.Cell(2, 4).Value = "Amount";
                ws.Cell(2, 5).Value = "User";
                foreach (var e in _db.Expenses.Include(x => x.User).OrderByDescending(x => x.Date).ToList())
                {
                    ws.Cell(row, 1).Value = e.Date.ToString("yyyy-MM-dd");
                    ws.Cell(row, 2).Value = e.Category;
                    ws.Cell(row, 3).Value = e.Description;
                    ws.Cell(row, 4).Value = (double)e.Amount;
                    ws.Cell(row, 5).Value = e.User?.Name ?? "-";
                    row++;
                }
                break;
            case "treasury":
                ws.Cell(2, 1).Value = "Date";
                ws.Cell(2, 2).Value = "Type";
                ws.Cell(2, 3).Value = "Amount";
                ws.Cell(2, 4).Value = "Description";
                ws.Cell(2, 5).Value = "User";
                foreach (var t in _db.Transactions.Include(x => x.User).OrderBy(x => x.Date).ToList())
                {
                    ws.Cell(row, 1).Value = t.Date.ToString("yyyy-MM-dd");
                    ws.Cell(row, 2).Value = t.Type;
                    ws.Cell(row, 3).Value = (double)t.Amount;
                    ws.Cell(row, 4).Value = t.Description;
                    ws.Cell(row, 5).Value = t.User?.Name ?? "-";
                    row++;
                }
                break;
        }

        ws.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        var contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        return File(stream.ToArray(), contentType, $"{type}_report.xlsx");
    }

    public IActionResult SalesChart()
    {
        var monthlySales = _db.Sales
            .Where(s => s.Status == "Active")
            .GroupBy(s => new { s.Date.Year, s.Date.Month })
            .Select(g => new { Year = g.Key.Year, Month = g.Key.Month, Total = g.Sum(s => s.GrandTotal) })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToList();

        return Json(monthlySales);
    }

    public IActionResult PurchasesChart()
    {
        var monthlyPurchases = _db.Purchases
            .Where(p => p.Status == "Active")
            .GroupBy(p => new { p.Date.Year, p.Date.Month })
            .Select(g => new { Year = g.Key.Year, Month = g.Key.Month, Total = g.Sum(p => p.GrandTotal) })
            .OrderBy(x => x.Year).ThenBy(x => x.Month)
            .ToList();

        return Json(monthlyPurchases);
    }

    public IActionResult CustomerDebts(int? customerId, DateTime? startDate, DateTime? endDate)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;

        var customers = _db.Customers.OrderBy(c => c.Name).ToList();
        ViewBag.Customers = customers;
        ViewBag.SelectedCustomerId = customerId;
        ViewBag.StartDate = startDate;
        ViewBag.EndDate = endDate;

        if (customerId == null)
        {
            var summary = _db.Customers
                .Select(c => new CustomerDebtSummaryViewModel
                {
                    CustomerId = c.Id,
                    CustomerName = c.Name,
                    Phone = c.Phone,
                    InvoicesTotal = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active").Sum(s => s.GrandTotal),
                    CashPaidTotal = _db.Sales.Where(s => s.CustomerId == c.Id && s.Status == "Active").Sum(s => s.PaidAmount),
                    InstallmentsPaidTotal = _db.InstallmentPayments.Where(ip => ip.Installment!.Sale!.CustomerId == c.Id && ip.Status == "Paid").Sum(ip => ip.PaidAmount ?? 0),
                    ChecksPaidTotal = _db.Checks.Where(ch => ch.CustomerId == c.Id && ch.Type == "Incoming" && ch.Status == "Cleared").Sum(ch => ch.Amount),
                    ReturnsTotal = _db.SaleReturns.Where(sr => sr.Sale!.CustomerId == c.Id).Sum(sr => sr.Total),
                    PaymentRecordsTotal = _db.PaymentRecords.Where(pr => pr.CustomerId == c.Id && pr.Type == "CustomerPayment").Sum(pr => pr.Amount)
                })
                .ToList();

            foreach (var item in summary)
            {
                item.NetDebt = item.InvoicesTotal - item.CashPaidTotal - item.InstallmentsPaidTotal - item.ChecksPaidTotal - item.ReturnsTotal - item.PaymentRecordsTotal;
            }

            ViewBag.Summary = summary;
            return View("CustomerDebtsSummary");
        }
        else
        {
            var customer = _db.Customers.Find(customerId);
            if (customer == null) return NotFound();
            ViewBag.Customer = customer;

            var ledger = new List<LedgerItemViewModel>();

            var salesQuery = _db.Sales.Where(s => s.CustomerId == customerId && s.Status == "Active");
            if (startDate != null) salesQuery = salesQuery.Where(s => s.Date >= startDate.Value);
            if (endDate != null) salesQuery = salesQuery.Where(s => s.Date <= endDate.Value);
            var sales = salesQuery.ToList();

            foreach (var s in sales)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = s.Date,
                    Description = _lang.IsArabic() ? $"فاتورة مبيعات #{s.InvoiceNumber}" : $"Sales Invoice #{s.InvoiceNumber}",
                    Reference = s.InvoiceNumber,
                    Debit = s.GrandTotal,
                    Credit = s.PaidAmount,
                    Type = "Invoice"
                });
            }

            // Installment payments
            var instQuery = _db.InstallmentPayments.Include(ip => ip.Installment).ThenInclude(i => i!.Sale)
                .Where(ip => ip.Installment!.Sale!.CustomerId == customerId && ip.Status == "Paid");
            if (startDate != null) instQuery = instQuery.Where(ip => ip.PaidDate >= startDate.Value);
            if (endDate != null) instQuery = instQuery.Where(ip => ip.PaidDate <= endDate.Value);
            var installments = instQuery.ToList();

            foreach (var ip in installments)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = ip.PaidDate ?? DateTime.UtcNow,
                    Description = _lang.IsArabic() ? $"سداد قسط للفاتورة #{ip.Installment!.Sale!.InvoiceNumber}" : $"Installment Payment for Sale #{ip.Installment!.Sale!.InvoiceNumber}",
                    Reference = ip.InstallmentId.ToString(),
                    Debit = 0,
                    Credit = ip.PaidAmount ?? 0,
                    Type = "Payment"
                });
            }

            // Checks
            var checkQuery = _db.Checks.Where(ch => ch.CustomerId == customerId && ch.Type == "Incoming" && ch.Status == "Cleared");
            if (startDate != null) checkQuery = checkQuery.Where(ch => ch.DueDate >= startDate.Value);
            if (endDate != null) checkQuery = checkQuery.Where(ch => ch.DueDate <= endDate.Value);
            var checks = checkQuery.ToList();

            foreach (var ch in checks)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = ch.DueDate,
                    Description = _lang.IsArabic() ? $"شيك مقبول ورقم الشيك: {ch.CheckNumber}" : $"Cleared Check #{ch.CheckNumber}",
                    Reference = ch.CheckNumber,
                    Debit = 0,
                    Credit = ch.Amount,
                    Type = "Payment"
                });
            }

            // Payment Records
            var paymentQuery = _db.PaymentRecords.Where(pr => pr.CustomerId == customerId && pr.Type == "CustomerPayment");
            if (startDate != null) paymentQuery = paymentQuery.Where(pr => pr.Date >= startDate.Value);
            if (endDate != null) paymentQuery = paymentQuery.Where(pr => pr.Date <= endDate.Value);
            var paymentRecords = paymentQuery.ToList();

            foreach (var pr in paymentRecords)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = pr.Date,
                    Description = _lang.IsArabic() ? $"دفعة نقدية - {pr.PaymentMethod}" : $"Payment - {pr.PaymentMethod}",
                    Reference = pr.Reference ?? pr.Id.ToString(),
                    Debit = 0,
                    Credit = pr.Amount,
                    Type = "Payment"
                });
            }

            // Returns
            var returnsQuery = _db.SaleReturns.Include(sr => sr.Sale).Where(sr => sr.Sale!.CustomerId == customerId);
            if (startDate != null) returnsQuery = returnsQuery.Where(sr => sr.Date >= startDate.Value);
            if (endDate != null) returnsQuery = returnsQuery.Where(sr => sr.Date <= endDate.Value);
            var returns = returnsQuery.ToList();

            foreach (var r in returns)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = r.Date,
                    Description = _lang.IsArabic() ? $"مرتجع مبيعات لـ #{r.Sale!.InvoiceNumber}" : $"Sales Return for #{r.Sale!.InvoiceNumber}",
                    Reference = r.Id.ToString(),
                    Debit = 0,
                    Credit = r.Total,
                    Type = "Return"
                });
            }

            ledger = ledger.OrderBy(x => x.Date).ToList();

            decimal runningBalance = 0;
            foreach (var item in ledger)
            {
                runningBalance += item.Debit - item.Credit;
                item.RunningBalance = runningBalance;
            }

            ViewBag.Ledger = ledger;
            return View("CustomerDebtsDetailed");
        }
    }

    public IActionResult SupplierPayables(int? supplierId, DateTime? startDate, DateTime? endDate)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;

        var suppliers = _db.Suppliers.OrderBy(s => s.Name).ToList();
        ViewBag.Suppliers = suppliers;
        ViewBag.SelectedSupplierId = supplierId;
        ViewBag.StartDate = startDate;
        ViewBag.EndDate = endDate;

        if (supplierId == null)
        {
            var summary = _db.Suppliers
                .Select(s => new SupplierPayableSummaryViewModel
                {
                    SupplierId = s.Id,
                    SupplierName = s.Name,
                    Phone = s.Phone,
                    PurchasesTotal = _db.Purchases.Where(p => p.SupplierId == s.Id && p.Status == "Active").Sum(p => p.GrandTotal),
                    CashPaidTotal = _db.Purchases.Where(p => p.SupplierId == s.Id && p.Status == "Active").Sum(p => p.PaidAmount),
                    ChecksPaidTotal = _db.Checks.Where(ch => ch.SupplierId == s.Id && ch.Type == "Outgoing" && ch.Status == "Cleared").Sum(ch => ch.Amount),
                    ReturnsTotal = _db.PurchaseReturns.Where(pr => pr.Purchase!.SupplierId == s.Id).Sum(pr => pr.Total),
                    PaymentRecordsTotal = _db.PaymentRecords.Where(pr => pr.SupplierId == s.Id && pr.Type == "SupplierPayment").Sum(pr => pr.Amount)
                })
                .ToList();

            foreach (var item in summary)
            {
                item.NetPayable = item.PurchasesTotal - item.CashPaidTotal - item.ChecksPaidTotal - item.ReturnsTotal - item.PaymentRecordsTotal;
            }

            ViewBag.Summary = summary;
            return View("SupplierPayablesSummary");
        }
        else
        {
            var supplier = _db.Suppliers.Find(supplierId);
            if (supplier == null) return NotFound();
            ViewBag.Supplier = supplier;

            var ledger = new List<LedgerItemViewModel>();

            var purchasesQuery = _db.Purchases.Where(p => p.SupplierId == supplierId && p.Status == "Active");
            if (startDate != null) purchasesQuery = purchasesQuery.Where(p => p.Date >= startDate.Value);
            if (endDate != null) purchasesQuery = purchasesQuery.Where(p => p.Date <= endDate.Value);
            var purchases = purchasesQuery.ToList();

            foreach (var p in purchases)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = p.Date,
                    Description = _lang.IsArabic() ? $"فاتورة مشتريات #{p.InvoiceNumber}" : $"Purchase Invoice #{p.InvoiceNumber}",
                    Reference = p.InvoiceNumber,
                    Debit = p.PaidAmount,
                    Credit = p.GrandTotal,
                    Type = "Invoice"
                });
            }

            // Checks
            var checkQuery = _db.Checks.Where(ch => ch.SupplierId == supplierId && ch.Type == "Outgoing" && ch.Status == "Cleared");
            if (startDate != null) checkQuery = checkQuery.Where(ch => ch.DueDate >= startDate.Value);
            if (endDate != null) checkQuery = checkQuery.Where(ch => ch.DueDate <= endDate.Value);
            var checks = checkQuery.ToList();

            foreach (var ch in checks)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = ch.DueDate,
                    Description = _lang.IsArabic() ? $"شيك صادر ومصرف ورقم الشيك: {ch.CheckNumber}" : $"Cleared Outgoing Check #{ch.CheckNumber}",
                    Reference = ch.CheckNumber,
                    Debit = ch.Amount,
                    Credit = 0,
                    Type = "Payment"
                });
            }

            // Payment Records
            var paymentQuery = _db.PaymentRecords.Where(pr => pr.SupplierId == supplierId && pr.Type == "SupplierPayment");
            if (startDate != null) paymentQuery = paymentQuery.Where(pr => pr.Date >= startDate.Value);
            if (endDate != null) paymentQuery = paymentQuery.Where(pr => pr.Date <= endDate.Value);
            var paymentRecords = paymentQuery.ToList();

            foreach (var pr in paymentRecords)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = pr.Date,
                    Description = _lang.IsArabic() ? $"دفعة للمورد - {pr.PaymentMethod}" : $"Supplier Payment - {pr.PaymentMethod}",
                    Reference = pr.Reference ?? pr.Id.ToString(),
                    Debit = pr.Amount,
                    Credit = 0,
                    Type = "Payment"
                });
            }

            // Returns
            var returnsQuery = _db.PurchaseReturns.Include(pr => pr.Purchase).Where(pr => pr.Purchase!.SupplierId == supplierId);
            if (startDate != null) returnsQuery = returnsQuery.Where(pr => pr.Date >= startDate.Value);
            if (endDate != null) returnsQuery = returnsQuery.Where(pr => pr.Date <= endDate.Value);
            var returns = returnsQuery.ToList();

            foreach (var r in returns)
            {
                ledger.Add(new LedgerItemViewModel
                {
                    Date = r.Date,
                    Description = _lang.IsArabic() ? $"مرتجع مشتريات لـ #{r.Purchase!.InvoiceNumber}" : $"Purchase Return for #{r.Purchase!.InvoiceNumber}",
                    Reference = r.Id.ToString(),
                    Debit = r.Total,
                    Credit = 0,
                    Type = "Return"
                });
            }

            ledger = ledger.OrderBy(x => x.Date).ToList();

            decimal runningBalance = 0;
            foreach (var item in ledger)
            {
                runningBalance += item.Credit - item.Debit;
                item.RunningBalance = runningBalance;
            }

            ViewBag.Ledger = ledger;
            return View("SupplierPayablesDetailed");
        }
    }

    public IActionResult TreasuryCashFlow(DateTime? startDate, DateTime? endDate, string? type)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.StartDate = startDate;
        ViewBag.EndDate = endDate;
        ViewBag.Type = type;

        var allTransactions = _db.Transactions.Include(t => t.User).OrderBy(t => t.Date).ToList();
        
        decimal runningBalance = 0;
        var ledger = new List<TreasuryLedgerItemViewModel>();

        foreach (var t in allTransactions)
        {
            runningBalance += t.Type == "Income" ? t.Amount : -t.Amount;

            if ((startDate == null || t.Date >= startDate.Value) &&
                (endDate == null || t.Date <= endDate.Value) &&
                (string.IsNullOrEmpty(type) || t.Type == type))
            {
                ledger.Add(new TreasuryLedgerItemViewModel
                {
                    Id = t.Id,
                    Date = t.Date,
                    Type = t.Type,
                    Amount = t.Amount,
                    Description = t.Description,
                    User = t.User?.Name ?? "-",
                    RelatedTo = t.RelatedTo,
                    IsAutomatic = t.IsAutomatic,
                    RunningBalance = runningBalance
                });
            }
        }

        ViewBag.Ledger = ledger;
        return View();
    }

    public IActionResult BalanceSheet(DateTime? date)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        
        var targetDate = date ?? DateTime.UtcNow;
        ViewBag.TargetDate = targetDate;

        var cashInTreasury = _db.Transactions.Where(t => t.Date <= targetDate)
            .Sum(t => t.Type == "Income" ? t.Amount : -t.Amount);

        var salesTotal = _db.Sales.Where(s => s.Status == "Active" && s.Date <= targetDate).Sum(s => s.GrandTotal);
        var salesCashPaid = _db.Sales.Where(s => s.Status == "Active" && s.Date <= targetDate).Sum(s => s.PaidAmount);
        var installmentsPaid = _db.InstallmentPayments.Where(ip => ip.Status == "Paid" && ip.PaidDate <= targetDate).Sum(ip => ip.PaidAmount ?? 0);
        var checksReceivedCleared = _db.Checks.Where(c => c.Type == "Incoming" && c.Status == "Cleared" && c.DueDate <= targetDate).Sum(c => c.Amount);
        var salesReturns = _db.SaleReturns.Where(sr => sr.Date <= targetDate).Sum(sr => sr.Total);
        var customerPayments = _db.PaymentRecords.Where(pr => pr.Type == "CustomerPayment" && pr.Date <= targetDate).Sum(pr => pr.Amount);

        var accountsReceivable = salesTotal - salesCashPaid - installmentsPaid - checksReceivedCleared - salesReturns - customerPayments;

        var currentStockAndCost = _db.Products.Select(p => new { p.Id, p.CurrentStock, p.CostPrice }).ToList();
        decimal stockValuation = 0;
        foreach (var p in currentStockAndCost)
        {
            var movementsAfterTarget = _db.StockMovements
                .Where(m => m.ProductId == p.Id && m.Date > targetDate)
                .ToList();
            
            decimal stockAtTargetDate = p.CurrentStock;
            foreach (var m in movementsAfterTarget)
            {
                if (m.Type == "In") stockAtTargetDate -= m.Quantity;
                else if (m.Type == "Out") stockAtTargetDate += m.Quantity;
            }
            if (stockAtTargetDate < 0) stockAtTargetDate = 0;
            stockValuation += stockAtTargetDate * p.CostPrice;
        }

        var purchasesTotal = _db.Purchases.Where(p => p.Status == "Active" && p.Date <= targetDate).Sum(p => p.GrandTotal);
        var purchasesCashPaid = _db.Purchases.Where(p => p.Status == "Active" && p.Date <= targetDate).Sum(p => p.PaidAmount);
        var checksPaidCleared = _db.Checks.Where(c => c.Type == "Outgoing" && c.Status == "Cleared" && c.DueDate <= targetDate).Sum(c => c.Amount);
        var purchasesReturns = _db.PurchaseReturns.Where(pr => pr.Date <= targetDate).Sum(pr => pr.Total);
        var supplierPayments = _db.PaymentRecords.Where(pr => pr.Type == "SupplierPayment" && pr.Date <= targetDate).Sum(pr => pr.Amount);

        var accountsPayable = purchasesTotal - purchasesCashPaid - checksPaidCleared - purchasesReturns - supplierPayments;

        // Revenue & Expenses for the period
        var totalRevenue = salesTotal;
        var totalCOGS = _db.SaleItems.Where(si => si.Sale!.Status == "Active" && si.Sale.Date <= targetDate).Sum(si => si.Product!.CostPrice * si.Quantity);
        var totalExpenses = _db.Expenses.Where(e => e.Date <= targetDate).Sum(e => e.Amount);

        var totalAssets = cashInTreasury + accountsReceivable + stockValuation;
        var totalLiabilities = accountsPayable;
        var equity = totalAssets - totalLiabilities;

        ViewBag.CashInTreasury = cashInTreasury;
        ViewBag.AccountsReceivable = accountsReceivable;
        ViewBag.StockValuation = stockValuation;
        ViewBag.TotalAssets = totalAssets;
        ViewBag.AccountsPayable = accountsPayable;
        ViewBag.TotalLiabilities = totalLiabilities;
        ViewBag.Equity = equity;
        ViewBag.TotalRevenue = totalRevenue;
        ViewBag.TotalCOGS = totalCOGS;
        ViewBag.TotalExpenses = totalExpenses;
        ViewBag.GrossProfit = totalRevenue - totalCOGS;
        ViewBag.NetProfit = totalRevenue - totalCOGS - totalExpenses;

        return View();
    }

    public IActionResult DebtAging()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;

        var today = DateTime.UtcNow.Date;

        var agingData = _db.Sales
            .Where(s => s.Status == "Active" && s.RemainingAmount > 0 && s.CustomerId != null)
            .Include(s => s.Customer)
            .ToList()
            .Select(s =>
            {
                var daysSinceDue = s.DueDate.HasValue ? (today - s.DueDate.Value.Date).Days : (today - s.Date.Date).Days;
                string ageBucket = daysSinceDue <= 0 ? "Current" :
                                   daysSinceDue <= 30 ? "30" :
                                   daysSinceDue <= 60 ? "60" :
                                   daysSinceDue <= 90 ? "90" : "Over90";
                return new
                {
                    CustomerName = s.Customer?.Name ?? "-",
                    InvoiceNumber = s.InvoiceNumber,
                    InvoiceDate = s.Date,
                    DueDate = s.DueDate,
                    TotalAmount = s.GrandTotal,
                    RemainingAmount = s.RemainingAmount,
                    DaysPastDue = daysSinceDue,
                    AgeBucket = ageBucket
                };
            })
            .OrderByDescending(x => x.DaysPastDue)
            .ToList();

        ViewBag.AgingData = agingData;

        // Summary by bucket
        ViewBag.CurrentTotal = agingData.Where(x => x.AgeBucket == "Current").Sum(x => x.RemainingAmount);
        ViewBag.Days30Total = agingData.Where(x => x.AgeBucket == "30").Sum(x => x.RemainingAmount);
        ViewBag.Days60Total = agingData.Where(x => x.AgeBucket == "60").Sum(x => x.RemainingAmount);
        ViewBag.Days90Total = agingData.Where(x => x.AgeBucket == "90").Sum(x => x.RemainingAmount);
        ViewBag.Over90Total = agingData.Where(x => x.AgeBucket == "Over90").Sum(x => x.RemainingAmount);

        return View();
    }

    public IActionResult MonthlyBudgets()
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        var budgets = _db.MonthlyBudgets.Include(b => b.GeneratedBy).OrderByDescending(b => b.Year).ThenByDescending(b => b.Month).ToList();
        return View(budgets);
    }

    [HttpPost]
    public IActionResult GenerateMonthlyBudget(int year, int month)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();

        var startDate = new DateTime(year, month, 1);
        var endDate = startDate.AddMonths(1).AddDays(-1);

        // Delete existing budget for this month
        var existing = _db.MonthlyBudgets.FirstOrDefault(b => b.Year == year && b.Month == month);
        if (existing != null) _db.MonthlyBudgets.Remove(existing);

        var cashInTreasury = _db.Transactions.Where(t => t.Date <= endDate)
            .Sum(t => t.Type == "Income" ? t.Amount : -t.Amount);

        var salesTotal = _db.Sales.Where(s => s.Status == "Active" && s.Date >= startDate && s.Date <= endDate).Sum(s => s.GrandTotal);
        var salesCost = _db.SaleItems.Where(si => si.Sale!.Status == "Active" && si.Sale.Date >= startDate && si.Sale.Date <= endDate)
            .Sum(si => si.Product!.CostPrice * si.Quantity);
        var expenses = _db.Expenses.Where(e => e.Date >= startDate && e.Date <= endDate).Sum(e => e.Amount);

        var accountsReceivable = _db.Sales.Where(s => s.Status == "Active" && s.Date <= endDate).Sum(s => s.RemainingAmount);
        var accountsPayable = _db.Purchases.Where(p => p.Status == "Active" && p.Date <= endDate).Sum(p => p.RemainingAmount);
        var stockValuation = _db.Products.Sum(p => p.CurrentStock * p.CostPrice);

        var totalAssets = cashInTreasury + accountsReceivable + stockValuation;
        var totalLiabilities = accountsPayable;

        var budget = new MonthlyBudget
        {
            Year = year,
            Month = month,
            CashInTreasury = cashInTreasury,
            AccountsReceivable = accountsReceivable,
            StockValuation = stockValuation,
            TotalAssets = totalAssets,
            AccountsPayable = accountsPayable,
            TotalLiabilities = totalLiabilities,
            TotalRevenue = salesTotal,
            TotalCOGS = salesCost,
            TotalExpenses = expenses,
            GrossProfit = salesTotal - salesCost,
            NetProfit = salesTotal - salesCost - expenses,
            Equity = totalAssets - totalLiabilities,
            GeneratedAt = DateTime.UtcNow,
            GeneratedByUserId = _auth.GetCurrentUserId()!.Value
        };

        _db.MonthlyBudgets.Add(budget);
        _db.SaveChanges();
        _auth.LogAudit("Generate", "MonthlyBudget", budget.Id, $"Generated budget for {year}/{month}");

        return RedirectToAction("MonthlyBudgets");
    }

    public IActionResult ComprehensiveReport(DateTime? startDate, DateTime? endDate)
    {
        if (!_auth.IsLoggedIn() || !_auth.HasPermission("Reports")) return Forbid();
        ViewBag.Lang = _lang;
        ViewBag.StartDate = startDate;
        ViewBag.EndDate = endDate;

        var salesQuery = _db.Sales.Where(s => s.Status == "Active");
        var saleItemsQuery = _db.SaleItems.Where(si => si.Sale!.Status == "Active");
        var purchasesQuery = _db.Purchases.Where(p => p.Status == "Active");
        var expensesQuery = _db.Expenses.AsQueryable();
        
        if (startDate != null)
        {
            var sd = startDate.Value.Date;
            salesQuery = salesQuery.Where(s => s.Date >= sd);
            saleItemsQuery = saleItemsQuery.Where(si => si.Sale!.Date >= sd);
            purchasesQuery = purchasesQuery.Where(p => p.Date >= sd);
            expensesQuery = expensesQuery.Where(e => e.Date >= sd);
        }
        if (endDate != null)
        {
            var ed = endDate.Value.Date.AddDays(1).AddTicks(-1);
            salesQuery = salesQuery.Where(s => s.Date <= ed);
            saleItemsQuery = saleItemsQuery.Where(si => si.Sale!.Date <= ed);
            purchasesQuery = purchasesQuery.Where(p => p.Date <= ed);
            expensesQuery = expensesQuery.Where(e => e.Date <= ed);
        }

        var totalSales = salesQuery.Sum(s => s.GrandTotal);
        var totalSalesCost = saleItemsQuery.Sum(si => si.Product!.CostPrice * si.Quantity);
        var grossProfit = totalSales - totalSalesCost;
        var totalExpenses = expensesQuery.Sum(e => e.Amount);
        var netProfit = grossProfit - totalExpenses;
        var totalPurchases = purchasesQuery.Sum(p => p.GrandTotal);
        
        var treasuryBalance = _db.Transactions.Sum(t => t.Type == "Income" ? t.Amount : -t.Amount);

        var totalProducts = _db.Products.Count();
        var stockValuation = _db.Products.Sum(p => p.CurrentStock * p.CostPrice);
        var lowStockCount = _db.Products.Where(p => p.CurrentStock <= p.LowStockAlert).Count();

        var totalReceivables = _db.Sales.Where(s => s.Status == "Active").Sum(s => s.RemainingAmount);
        var totalPayables = _db.Purchases.Where(p => p.Status == "Active").Sum(p => p.RemainingAmount);
        var netLiquidPosition = treasuryBalance + totalReceivables - totalPayables;

        var incomingPendingChecks = _db.Checks.Where(c => c.Type == "Incoming" && c.Status == "Pending").Sum(c => c.Amount);
        var incomingClearedChecks = _db.Checks.Where(c => c.Type == "Incoming" && c.Status == "Cleared").Sum(c => c.Amount);
        var outgoingPendingChecks = _db.Checks.Where(c => c.Type == "Outgoing" && c.Status == "Pending").Sum(c => c.Amount);
        var outgoingClearedChecks = _db.Checks.Where(c => c.Type == "Outgoing" && c.Status == "Cleared").Sum(c => c.Amount);

        var costCenterExpenses = expensesQuery
            .Where(e => e.CostCenterId != null)
            .GroupBy(e => e.CostCenter!.Name)
            .Select(g => new { CostCenterName = g.Key, Total = g.Sum(e => e.Amount) })
            .ToDictionary(x => x.CostCenterName, x => x.Total);

        var costCenterSales = salesQuery
            .Where(s => s.CostCenterId != null)
            .GroupBy(s => s.CostCenter!.Name)
            .Select(g => new { CostCenterName = g.Key, Total = g.Sum(s => s.GrandTotal) })
            .ToDictionary(x => x.CostCenterName, x => x.Total);

        ViewBag.TotalSales = totalSales;
        ViewBag.TotalSalesCost = totalSalesCost;
        ViewBag.GrossProfit = grossProfit;
        ViewBag.TotalExpenses = totalExpenses;
        ViewBag.NetProfit = netProfit;
        ViewBag.TotalPurchases = totalPurchases;
        ViewBag.TreasuryBalance = treasuryBalance;

        ViewBag.TotalProducts = totalProducts;
        ViewBag.StockValuation = stockValuation;
        ViewBag.LowStockCount = lowStockCount;

        ViewBag.TotalReceivables = totalReceivables;
        ViewBag.TotalPayables = totalPayables;
        ViewBag.NetLiquidPosition = netLiquidPosition;

        ViewBag.IncomingPendingChecks = incomingPendingChecks;
        ViewBag.IncomingClearedChecks = incomingClearedChecks;
        ViewBag.OutgoingPendingChecks = outgoingPendingChecks;
        ViewBag.OutgoingClearedChecks = outgoingClearedChecks;

        ViewBag.CostCenterExpenses = costCenterExpenses;
        ViewBag.CostCenterSales = costCenterSales;

        return View();
    }
}

public class CustomerDebtSummaryViewModel
{
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public decimal InvoicesTotal { get; set; }
    public decimal CashPaidTotal { get; set; }
    public decimal InstallmentsPaidTotal { get; set; }
    public decimal ChecksPaidTotal { get; set; }
    public decimal ReturnsTotal { get; set; }
    public decimal PaymentRecordsTotal { get; set; }
    public decimal NetDebt { get; set; }
}

public class SupplierPayableSummaryViewModel
{
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public decimal PurchasesTotal { get; set; }
    public decimal CashPaidTotal { get; set; }
    public decimal ChecksPaidTotal { get; set; }
    public decimal ReturnsTotal { get; set; }
    public decimal PaymentRecordsTotal { get; set; }
    public decimal NetPayable { get; set; }
}

public class LedgerItemViewModel
{
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal RunningBalance { get; set; }
    public string Type { get; set; } = string.Empty;
}

public class TreasuryLedgerItemViewModel
{
    public int Id { get; set; }
    public DateTime Date { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public string User { get; set; } = string.Empty;
    public string? RelatedTo { get; set; }
    public bool IsAutomatic { get; set; }
    public decimal RunningBalance { get; set; }
}
