using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AccountingSystem.Models;

// ========== TENANT & AUDIT INTERFACES ==========
public interface ICompanyScoped
{
    int CompanyId { get; set; }
}

public interface IAuditable
{
    int CreatedById { get; set; }
    int? UpdatedById { get; set; }
    DateTime CreatedAt { get; set; }
    DateTime? UpdatedAt { get; set; }
}

// ========== MULTI-TENANT COMPANY ==========
public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? TaxNumber { get; set; }
    public string? Currency { get; set; } = "EGP";
    public string? CurrencyAr { get; set; } = "جنيه";
    public bool EnableVat { get; set; } = false;
    public decimal VatRate { get; set; } = 14;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ========== ADVANCED FEATURES: Multi-Currency ==========
public class Currency : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public decimal ExchangeRate { get; set; } = 1;
    public bool IsDefault { get; set; } = false;
    public bool IsActive { get; set; } = true;
}

// ========== ADVANCED FEATURES: Cost Centers ==========
public class CostCenter : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

// ========== ADVANCED FEATURES: Multiple Warehouses ==========
public class Warehouse : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? Location { get; set; }
    public bool IsActive { get; set; } = true;
}

public class StockMovement : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int? FromWarehouseId { get; set; }
    public Warehouse? FromWarehouse { get; set; }
    public int? ToWarehouseId { get; set; }
    public Warehouse? ToWarehouse { get; set; }
    public string Type { get; set; } = "In"; // In, Out, Transfer
    public decimal Quantity { get; set; }
    public string? Reference { get; set; }
    public int? ReferenceId { get; set; }
    public string? Notes { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public int UserId { get; set; }
    public User? User { get; set; }
}

// ========== ADVANCED FEATURES: Checks Management ==========
public class Check : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Type { get; set; } = "Incoming"; // Incoming, Outgoing
    public string CheckNumber { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Cleared, Bounced, Cancelled
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public int? SaleId { get; set; }
    public Sale? Sale { get; set; }
    public int? PurchaseId { get; set; }
    public Purchase? Purchase { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int UserId { get; set; }
    public User? User { get; set; }
}

// ========== ADVANCED FEATURES: Installments ==========
public class Installment : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DownPayment { get; set; }
    public int NumberOfInstallments { get; set; }
    public decimal InstallmentAmount { get; set; }
    public DateTime StartDate { get; set; }
    public string Status { get; set; } = "Active"; // Active, Completed, Defaulted
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int UserId { get; set; }
    public User? User { get; set; }
    public ICollection<InstallmentPayment>? Payments { get; set; }
}

public class InstallmentPayment : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int InstallmentId { get; set; }
    public Installment? Installment { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Amount { get; set; }
    public decimal? PaidAmount { get; set; }
    public DateTime? PaidDate { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue
}

// ========== ADVANCED FEATURES: Notifications ==========
public class Notification : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string Type { get; set; } = "Info"; // Info, Warning, Danger, Success
    public string Title { get; set; } = string.Empty;
    public string TitleAr { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string MessageAr { get; set; } = string.Empty;
    public string? Link { get; set; }
    public string? Entity { get; set; }
    public int? EntityId { get; set; }
    public bool IsRead { get; set; } = false;
    public bool IsGlobal { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ========== ADVANCED FEATURES: Email Settings ==========
public class EmailSetting : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string SmtpServer { get; set; } = "smtp.gmail.com";
    public int SmtpPort { get; set; } = 587;
    public string SmtpUsername { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;
    public bool IsActive { get; set; } = false;
}

// ========== EXISTING MODELS ==========

public class User : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Cashier"; // Admin, Manager, Cashier, Storekeeper
    public bool IsActive { get; set; } = true;
    public bool IsHost { get; set; } = false;
    public string Language { get; set; } = "ar";
    public string Theme { get; set; } = "light";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public UserPermission? Permission { get; set; }
    public ICollection<AuditLog>? AuditLogs { get; set; }
}

public class UserPermission : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public bool CanSales { get; set; } = false;
    public bool CanPurchases { get; set; } = false;
    public bool CanInventory { get; set; } = false;
    public bool CanReports { get; set; } = false;
    public bool CanUsers { get; set; } = false;
    public bool CanPrices { get; set; } = false;
    public bool CanCustomers { get; set; } = false;
    public bool CanSuppliers { get; set; } = false;
    public bool CanTreasury { get; set; } = false;
    public bool CanExpenses { get; set; } = false;
    public bool CanPayments { get; set; } = false;
    public bool CanSettings { get; set; } = false;
    public bool CanAuditLog { get; set; } = false;
    public bool CanExport { get; set; } = false;
}

public class Category : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<Product>? Products { get; set; }
}

public class Product : ICompanyScoped, IAuditable
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public int CategoryId { get; set; }
    public Category? Category { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal CostPrice { get; set; }
    public int LowStockAlert { get; set; } = 5;
    public int ReorderPoint { get; set; } = 10;
    public decimal CurrentStock { get; set; }
    public string Unit { get; set; } = "piece";
    public string? Image { get; set; }
    public string? SerialNumber { get; set; }
    public DateTime? WarrantyStart { get; set; }
    public DateTime? WarrantyEnd { get; set; }
    public int? DefaultWarehouseId { get; set; }
    public Warehouse? DefaultWarehouse { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public int? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ICollection<SaleItem>? SaleItems { get; set; }
    public ICollection<PurchaseItem>? PurchaseItems { get; set; }
    public ICollection<StockMovement>? StockMovements { get; set; }
    public ICollection<WarehouseStock>? WarehouseStocks { get; set; }
}

public class Customer : ICompanyScoped, IAuditable
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public decimal TotalPurchases { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public int? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ICollection<Sale>? Sales { get; set; }
}

public class Supplier : ICompanyScoped, IAuditable
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public decimal TotalSales { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public int? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ICollection<Purchase>? Purchases { get; set; }
}

public class Treasury : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Transaction>? Transactions { get; set; }
}

public class Transaction : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int TreasuryId { get; set; }
    public Treasury? Treasury { get; set; }
    public string Type { get; set; } = "Income"; // Income, Expense
    public decimal Amount { get; set; }
    public string? Description { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public string? RelatedTo { get; set; }
    public int? RelatedId { get; set; }
    public bool IsAutomatic { get; set; } = true;
    public int UserId { get; set; }
    public User? User { get; set; }
}

public class Sale : ICompanyScoped, IAuditable
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal TaxRate { get; set; }
    public decimal GrandTotal { get; set; }
    public string PaymentType { get; set; } = "Cash";
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = "Active";
    public int? CurrencyId { get; set; }
    public Currency? Currency { get; set; }
    public decimal CurrencyRate { get; set; } = 1;
    public int? CostCenterId { get; set; }
    public CostCenter? CostCenter { get; set; }
    public int? WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public int? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ICollection<SaleItem>? Items { get; set; }
    public ICollection<SaleReturn>? Returns { get; set; }
    public ICollection<Check>? Checks { get; set; }
    public ICollection<Installment>? Installments { get; set; }
}

public class SaleItem : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

public class Purchase : ICompanyScoped, IAuditable
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal TaxRate { get; set; }
    public decimal GrandTotal { get; set; }
    public string PaymentType { get; set; } = "Cash";
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = "Active";
    public int? CurrencyId { get; set; }
    public Currency? Currency { get; set; }
    public decimal CurrencyRate { get; set; } = 1;
    public int? CostCenterId { get; set; }
    public CostCenter? CostCenter { get; set; }
    public int? WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public int? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public ICollection<PurchaseItem>? Items { get; set; }
    public ICollection<PurchaseReturn>? Returns { get; set; }
    public ICollection<Check>? Checks { get; set; }
}

public class PurchaseItem : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int PurchaseId { get; set; }
    public Purchase? Purchase { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

public class SaleReturn : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int SaleId { get; set; }
    public Sale? Sale { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public decimal Total { get; set; }
    public string? Reason { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public ICollection<SaleReturnItem>? Items { get; set; }
}

public class SaleReturnItem : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int SaleReturnId { get; set; }
    public SaleReturn? SaleReturn { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

public class PurchaseReturn : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int PurchaseId { get; set; }
    public Purchase? Purchase { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public decimal Total { get; set; }
    public string? Reason { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public ICollection<PurchaseReturnItem>? Items { get; set; }
}

public class PurchaseReturnItem : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int PurchaseReturnId { get; set; }
    public PurchaseReturn? PurchaseReturn { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

public class AuditLog
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
    public int? CompanyId { get; set; }
}

public class BackupSetting : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public bool AutoBackup { get; set; } = false;
    public string Frequency { get; set; } = "Daily";
    public DateTime? LastBackup { get; set; }
    public string? BackupPath { get; set; }
}

// ========== WAREHOUSE STOCK PER LOCATION ==========
public class WarehouseStock : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public decimal Quantity { get; set; }
}

// ========== EXPENSES ==========
public class Expense : ICompanyScoped, IAuditable
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Category { get; set; } = "General";
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public int? CostCenterId { get; set; }
    public CostCenter? CostCenter { get; set; }
    public string? AttachmentPath { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int CreatedById { get; set; }
    public User? CreatedBy { get; set; }
    public int? UpdatedById { get; set; }
    public User? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

// ========== PAYMENT RECORDS ==========
public class PaymentRecord : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Type { get; set; } = "CustomerPayment";
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

// ========== PURCHASE ORDER ==========
public class PurchaseOrder : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDelivery { get; set; }
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal GrandTotal { get; set; }
    public string Status { get; set; } = "Draft";
    public int? ConvertedPurchaseId { get; set; }
    public Purchase? ConvertedPurchase { get; set; }
    public string? Notes { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<PurchaseOrderItem>? Items { get; set; }
}

public class PurchaseOrderItem : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

// ========== SALES QUOTATION ==========
public class SalesQuotation : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string QuoteNumber { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTime Date { get; set; } = DateTime.UtcNow;
    public DateTime? ValidUntil { get; set; }
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal GrandTotal { get; set; }
    public string Status { get; set; } = "Draft";
    public int? ConvertedSaleId { get; set; }
    public Sale? ConvertedSale { get; set; }
    public string? Notes { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<SalesQuotationItem>? Items { get; set; }
}

public class SalesQuotationItem : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int SalesQuotationId { get; set; }
    public SalesQuotation? SalesQuotation { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
}

// ========== COST METHOD SETTING ==========
public class CostMethodSetting : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string Method { get; set; } = "Average";
}

// ========== MONTHLY BUDGET SNAPSHOT ==========
public class MonthlyBudget : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal CashInTreasury { get; set; }
    public decimal AccountsReceivable { get; set; }
    public decimal StockValuation { get; set; }
    public decimal TotalAssets { get; set; }
    public decimal AccountsPayable { get; set; }
    public decimal TotalLiabilities { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalCOGS { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal NetProfit { get; set; }
    public decimal Equity { get; set; }
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public int GeneratedByUserId { get; set; }
    public User? GeneratedBy { get; set; }
}

// ========== AI PREDICTION CACHE ==========
public class AiPrediction : ICompanyScoped
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string PredictionType { get; set; } = ""; // SalesForecast, StockPrediction
    public string EntityType { get; set; } = "";     // Product, Customer, Category
    public int? EntityId { get; set; }
    public string Label { get; set; } = "";
    public string LabelAr { get; set; } = "";
    public decimal PredictedValue { get; set; }
    public decimal? Confidence { get; set; }
    public string Period { get; set; } = ""; // next_month, next_quarter
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
}
