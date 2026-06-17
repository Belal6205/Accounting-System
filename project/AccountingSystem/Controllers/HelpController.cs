using Microsoft.AspNetCore.Mvc;
using AccountingSystem.Models;

namespace AccountingSystem.Controllers;

public class HelpController : Controller
{
    private readonly AuthHelper _auth;
    private readonly LanguageService _lang;

    public HelpController(AuthHelper auth, LanguageService lang)
    {
        _auth = auth;
        _lang = lang;
    }

    static HelpController()
    {
        // Auto‑populate missing help entries for all MVC actions
        var assembly = typeof(HelpController).Assembly;
        var controllerTypes = assembly.GetTypes()
            .Where(t => typeof(Microsoft.AspNetCore.Mvc.Controller).IsAssignableFrom(t) && !t.IsAbstract);

        foreach (var ct in controllerTypes)
        {
            var area = ct.Namespace?.Split('.').LastOrDefault() ?? "home";
            var methods = ct.GetMethods(System.Reflection.BindingFlags.Instance |
                                        System.Reflection.BindingFlags.Public |
                                        System.Reflection.BindingFlags.DeclaredOnly)
                              .Where(m => !m.IsSpecialName && !m.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.NonActionAttribute), false).Any());

            foreach (var m in methods)
            {
                var key = $"{area}_{m.Name}".ToLower();
                if (!PageHelp.ContainsKey(key))
                {
                    PageHelp[key] = (en: $"Help content for {area}/{m.Name} is not yet defined.",
                                     ar: $"محتوى المساعدة لـ {area}/{m.Name} غير معرف بعد.");
                }
            }
        }
    }

    [HttpPost]
    public IActionResult GetPageHelp(string area, string action)
    {
        if (!_auth.IsLoggedIn()) return Json(new { help = "" });
        var key = $"{area}_{action}".ToLower();
        var isAr = _lang.IsArabic();
        var help = PageHelp.TryGetValue(key, out var h) ? (isAr ? h.ar : h.en) : "";
        return Json(new { help });
    }

    public IActionResult Shortcuts()
    {
        if (!_auth.IsLoggedIn()) return Forbid();
        ViewBag.Lang = _lang;
        return PartialView();
    }

    public static readonly Dictionary<string, (string en, string ar)> PageHelp = new()
    {
        ["home_index"] = (
            "Shows today's sales, profit, top products, recent sales, low-stock alerts, and customer/supplier totals.",
            "تعرض مبيعات اليوم والأرباح وأفضل المنتجات وآخر المبيعات وتنبيهات المخزون المنخفض وإجمالي العملاء والموردين."
        ),
        ["sales_index"] = (
            "List all sale invoices. Use the search box to find invoices by number, customer, or date. Click Create Invoice to add a new sale.",
            "قائمة بجميع فواتير المبيعات. استخدم البحث للعثور على فواتير حسب الرقم أو العميل أو التاريخ. انقر إنشاء فاتورة لإضافة مبيعات جديدة."
        ),
        ["sales_create"] = (
            "Select a customer, add products with quantities and prices. Choose Cash or Credit payment. Credit sales create a customer receivable.",
            "اختر العميل، أضف المنتجات بالكميات والأسعار. اختر نقداً أو آجلاً. المبيعات الآجلة تسجل مديونية على العميل."
        ),
        ["purchases_index"] = (
            "List all purchase invoices. Search by supplier, invoice number, or date. Create Invoice for new purchases.",
            "قائمة بجميع فواتير المشتريات. ابحث حسب المورد أو رقم الفاتورة أو التاريخ. أنشئ فاتورة لمشتريات جديدة."
        ),
        ["purchases_create"] = (
            "Select a supplier and products. Cash purchases debit treasury; credit purchases create a supplier payable.",
            "اختر المورد والمنتجات. المشتريات النقدية تسجل مصروفاً في الخزينة؛ الآجلة تسجل مستحقاً للمورد."
        ),
        ["products_index"] = (
            "Manage your product catalog: add, edit, search by name or barcode, view stock levels, and export data.",
            "إدارة كتالوج المنتجات: إضافة، تعديل، بحث بالاسم أو الباركود، عرض مستويات المخزون، وتصدير البيانات."
        ),
        ["customers_index"] = (
            "Manage customers: add, edit, view total purchases, and check outstanding balances.",
            "إدارة العملاء: إضافة، تعديل، عرض إجمالي المشتريات، والتحقق من الأرصدة المستحقة."
        ),
        ["suppliers_index"] = (
            "Manage suppliers: add, edit, view total purchases, and check amounts owed.",
            "إدارة الموردين: إضافة، تعديل، عرض إجمالي المشتريات، والتحقق من المبالغ المستحقة."
        ),
        ["treasury_index"] = (
            "View all income and expense transactions with running balance. Use filters by date range and type.",
            "عرض جميع معاملات الإيرادات والمصروفات مع الرصيد الجاري. استخدم التصفية حسب التاريخ والنوع."
        ),
        ["reports_index"] = (
            "Access financial reports: Profit & Loss, Balance Sheet, Cash Flow, Customer/Supplier Ledgers, Stock Valuation, and Debt Aging.",
            "الوصول إلى التقارير المالية: الأرباح والخسائر، الميزانية، التدفق النقدي، كشوف العملاء والموردين، تقييم المخزون، وأعمار الديون."
        ),
        ["reports_profitloss"] = (
            "Shows revenue, COGS, gross profit, operating expenses, and net profit with month-over-month comparison.",
            "يعرض الإيرادات وتكلفة البضاعة المباعة وإجمالي الربح والمصاريف التشغيلية وصافي الربح مع مقارنة بالشهر السابق."
        ),
        ["reports_balancesheet"] = (
            "Monthly balance sheet: Assets (cash + receivables + inventory) vs Liabilities (payables) and Equity (retained earnings).",
            "الميزانية الشهرية: الأصول (نقدية + مديونيات + مخزون) مقابل الخصوم (مستحقات) وحقوق الملكية (أرباح مبقاة)."
        ),
        ["smart_index"] = (
            "Analytics dashboard showing top-selling products and days-until-stockout estimates.",
            "لوحة تحليلات تعرض المنتجات الأكثر مبيعاً وأيام نفاد المخزون المتوقعة."
        ),
        ["smart_predictions"] = (
            "AI-powered sales forecasts per product (weighted moving average) and stock-out risk predictions with suggested order quantities.",
            "توقعات مبيعات لكل منتج (متوسط متحرك مرجح) وتوقعات مخاطر نفاد المخزون مع كميات الطلب المقترحة."
        ),
        ["smart_cashflow"] = (
            "Predicts end-of-next-month treasury balance using current balance + expected receivables - expected payables - avg expenses - recurring costs.",
            "توقع رصيد الخزينة نهاية الشهر القادم باستخدام الرصيد الحالي + المتحصلات - المدفوعات - متوسط المصروفات - التكاليف المتكررة."
        ),
        ["smart_creditrisk"] = (
            "Customer credit scoring based on overdue amounts, payment ratios, average payment days, and recency of activity.",
            "تسجيل مخاطر الائتمان للعملاء بناءً على المبالغ المتأخرة ونسب السداد ومتوسط أيام السداد وآخر نشاط."
        ),
        ["smart_anomalies"] = (
            "Statistical anomaly detection (Z-Score) flagging unusual transactions and out-of-hours entries.",
            "كشف الأنشطة غير المعتادة إحصائياً (Z-Score) مع تحديد المعاملات غير الطبيعية وخارج أوقات العمل."
        ),
        ["users_index"] = (
            "Manage system users: add, edit roles, reset passwords, and view audit logs.",
            "إدارة مستخدمي النظام: إضافة، تعديل الصلاحيات، إعادة تعيين كلمة المرور، وعرض سجل العمليات."
        ),
        ["settings_index"] = (
            "Configure company info, cost method, currencies, cost centers, tax, email SMTP, backup, and more.",
            "إعدادات الشركة، طريقة التكلفة، العملات، مراكز التكلفة، الضريبة، البريد SMTP، النسخ الاحتياطي، وغيرها."
        ),
        ["checks_index"] = (
            "Track incoming and outgoing checks. Change status to Cleared to auto-post to treasury.",
            "متابعة الشيكات الصادرة والواردة. تغيير الحالة إلى مصرف ينعكس تلقائياً على الخزينة."
        ),
        ["expenses_index"] = (
            "Record operating expenses with category, amount, receipt attachment, and date.",
            "تسجيل المصاريف التشغيلية مع التصنيف والمبلغ وإرفاق صورة الفاتورة والتاريخ."
        ),
        ["warehouses_index"] = (
            "Manage warehouse locations, view stock per warehouse, and transfer inventory between locations.",
            "إدارة مواقع المخازن، عرض المخزون لكل مخزن، ونقل المخزون بين المواقع."
        ),
        ["installments_index"] = (
            "Create installment plans for credit sales and track monthly payments.",
            "إنشاء خطط تقسيط للمبيعات الآجلة ومتابعة الدفعات الشهرية."
        ),
        ["monthlybudgets_index"] = (
            "Set monthly budget targets for expense categories and compare against actual spending.",
            "تحديد أهداف الميزانية الشهرية لتصنيفات المصاريف ومقارنتها بالمصروف الفعلي."
        ),
        ["debtaging_index"] = (
            "View customer receivables classified by aging buckets: Current, 30, 60, 90, Over 90 days.",
            "عرض مديونيات العملاء مصنفة حسب الفترة: حالي، 30، 60، 90، أكثر من 90 يوماً."
        ),
        ["productcard_index"] = (
            "Detailed per-product report showing stock movements, monthly sales, suppliers, and valuation.",
            "تقرير مفصل لكل منتج يعرض حركة المخزون والمبيعات الشهرية والموردين والتقييم."
        ),
        ["movements_index"] = (
            "Complete log of all stock transactions across all products with date and warehouse filtering.",
            "سجل كامل لجميع حركات المخزون لجميع المنتجات مع تصفية بالتاريخ والمخزن."
        ),
        ["transfers_create"] = (
            "Move stock quantities from one warehouse to another. Ensure the source warehouse has sufficient stock.",
            "نقل كميات المخزون من مخزن إلى آخر. تأكد من وجود رصيد كافٍ في مخزن المصدر."
        ),
        ["purchaseorders_index"] = (
            "Manage purchase orders: create, approve, send, and convert to purchase invoices upon delivery.",
            "إدارة أوامر الشراء: إنشاء، اعتماد، إرسال، وتحويل إلى فواتير مشتريات عند الاستلام."
        ),
        ["quotations_index"] = (
            "Manage sales quotations: create, approve, send to customers, and convert to sale invoices on acceptance.",
            "إدارة عروض الأسعار: إنشاء، اعتماد، إرسال للعملاء، وتحويل إلى فواتير مبيعات عند الموافقة."
        ),
        ["quotations_create"] = (
            "Create a sales quotation for a customer. Once accepted, convert it to a sale invoice.",
            "إنشاء عرض سعر لعميل. بعد الموافقة، يمكن تحويله إلى فاتورة مبيعات."
        ),
        ["auth_login"] = (
            "Enter your email and password to log in. New users can register from the link below.",
            "أدخل بريدك الإلكتروني وكلمة المرور. يمكن للمستخدمين الجدد التسجيل من الرابط أدناه."
        ),
        ["auth_register"] = (
            "Create a new company account. A new company and admin user will be created automatically.",
            "إنشاء حساب شركة جديد. سيتم إنشاء شركة جديدة ومدير افتراضي تلقائياً."
        ),
        // New help entries for comprehensive report and AI features
        ["reports_comprehensivereport"] = (
            "Detailed comprehensive financial and inventory report with charts and export options.",
            "تقرير شامل للمالية والمخزون مع الرسوم البيانية وخيارات التصدير."
        ),
        ["smart_dashboard"] = (
            "AI‑powered dashboard showing top‑selling products, stock‑out predictions, and cash‑flow forecasts.",
            "لوحة تحليلات AI تعرض أعلى المنتجات مبيعاً وتوقع نفاد المخزون وتوقع التدفق النقدي."
        ),
        ["smart_predictions"] = (
            "Sales and inventory predictions generated by weighted moving averages and AI models.",
            "توقعات المبيعات والمخزون التي تم إنشاؤها باستخدام المتوسط المتحرك المرجح ونماذج AI."
        ),
        ["smart_cashflow"] = (
            "Cash‑flow forecast for the next month based on current balance, receivables, and payables.",
            "توقع التدفق النقدي للشهر التالي استناداً إلى الرصيد الحالي ومبالغ المستحقات والمدفوعات."
        ),
        ["smart_creditrisk"] = (
            "Customer credit risk scoring based on overdue amounts, payment ratios, and recent activity.",
            "تقييم مخاطر ائتمان العملاء بناءً على المبالغ المتأخرة ونسب السداد والنشاط الأخير."
        ),
        ["smart_anomalies"] = (
            "Statistical anomaly detection (Z‑Score) for unusual transactions and out‑of‑hours entries.",
            "الكشف عن الأنشطة غير المعتادة إحصائياً (Z‑Score) للمعاملات غير العادية وخارج أوقات العمل."
        ),
        ["smart_suggestions"] = (
            "Automated purchase suggestions for low‑stock items with recommended order quantities.",
            "اقتراحات شراء تلقائية للبضائع منخفضة المخزون مع كميات الطلب المقترحة."
        )
    };

    public static string GetHelpText(string area, string action, LanguageService lang)
    {
        var key = $"{area}_{action}".ToLower();
        if (PageHelp.TryGetValue(key, out var help))
            return lang.IsArabic() ? help.ar : help.en;
        return "";
    }
}
