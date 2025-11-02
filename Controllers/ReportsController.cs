using BikeStores_Website.Models;
using BikeStores_Website.Models.ViewModels;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace BikeStores_Website.Controllers
{
    public class ReportsController : Controller
    {
        private readonly BikeStoresEntities db = new BikeStoresEntities();

        // GET: Reports
        public async Task<ActionResult> Index(string reportType, string fileType, string fileName, string description, string actionType)
        {
            var model = new ReportsViewModel
            {
                SelectedReportType = reportType ?? "Sales",
                FileName = string.IsNullOrEmpty(fileName) ? "BikeStore_Report" : fileName,
                Description = description,
                Archive = (List<SavedReport>)(Session["ReportArchive"] ?? new List<SavedReport>())
            };

            if (actionType == "Preview" || actionType == "Generate")
            {
                await LoadReportDataAsync(model);
            }

            if (actionType == "Generate")
            {
                var fileBytes = await GenerateReportFileAsync(model);
                return File(fileBytes, "application/pdf", $"{model.FileName}.pdf");
            }

            return View(model);
        }

        // Download saved report
        public ActionResult Download(string fileName)
        {
            var archive = (List<SavedReport>)(Session["ReportArchive"] ?? new List<SavedReport>());
            var report = archive.FirstOrDefault(r => r.FileName == fileName);
            if (report == null)
            {
                TempData["ErrorMessage"] = "Report not found in archive.";
                return RedirectToAction("Index");
            }

            return File(report.FileBytes, "application/pdf", $"{report.FileName}.pdf");
        }

        // View saved report (preview in browser)
        public ActionResult ViewReport(string fileName)
        {
            var archive = (List<SavedReport>)(Session["ReportArchive"] ?? new List<SavedReport>());
            var report = archive.FirstOrDefault(r => r.FileName == fileName);
            if (report == null)
            {
                TempData["ErrorMessage"] = "Report not found in archive.";
                return RedirectToAction("Index");
            }

            return File(report.FileBytes, "application/pdf");
        }

        // Delete saved report
        [HttpPost]
        public ActionResult Delete(string fileName)
        {
            var archive = (List<SavedReport>)(Session["ReportArchive"] ?? new List<SavedReport>());
            var reportToRemove = archive.FirstOrDefault(r => r.FileName == fileName);
            if (reportToRemove != null)
            {
                archive.Remove(reportToRemove);
                Session["ReportArchive"] = archive;
                TempData["SuccessMessage"] = $"Report '{fileName}' deleted successfully from archive.";
            }
            else
            {
                TempData["ErrorMessage"] = "Report not found in archive.";
            }
            return RedirectToAction("Index");
        }

        // Clear all reports
        public ActionResult ClearArchive()
        {
            var archive = (List<SavedReport>)(Session["ReportArchive"] ?? new List<SavedReport>());
            int count = archive.Count;

            Session["ReportArchive"] = new List<SavedReport>();
            TempData["SuccessMessage"] = $"All reports ({count}) have been cleared from archive.";

            return RedirectToAction("Index");
        }

        // Load report data
        private async Task LoadReportDataAsync(ReportsViewModel model)
        {
            switch (model.SelectedReportType)
            {
                case "Sales":
                    await LoadSalesReport(model);
                    break;
                case "StaffPerformance":
                    await LoadStaffPerformanceReport(model);
                    break;
                case "CustomerOrders":
                    await LoadCustomerOrdersReport(model);
                    break;
                case "ProductSales":
                    await LoadProductSalesReport(model);
                    break;
            }
        }

        private async Task LoadStaffPerformanceReport(ReportsViewModel model)
        {
            var staffData = await db.staffs
                .Select(s => new
                {
                    StaffName = s.first_name + " " + s.last_name,
                    StoreName = s.store.store_name,
                    TotalOrders = s.orders.Count(o => o.order_status == 4),
                    TotalRevenue = s.orders
                        .Where(o => o.order_status == 4)
                        .SelectMany(o => o.order_items)
                        .Sum(oi => (decimal?)(oi.quantity * oi.list_price * (1 - oi.discount))) ?? 0
                })
                .Where(s => s.TotalOrders > 0)
                .OrderByDescending(s => s.TotalRevenue)
                .Take(10)
                .ToListAsync();

            model.ChartLabels = staffData.Select(s => s.StaffName).ToList();
            model.ChartData = staffData.Select(s => (double)s.TotalRevenue).ToList();

            model.TableHeaders = new List<string> { "Staff Name", "Store", "Total Orders", "Total Revenue" };
            model.TableRows = staffData
                .Select(s => new List<string>
                {
                    s.StaffName,
                    s.StoreName,
                    s.TotalOrders.ToString(),
                    "R " + s.TotalRevenue.ToString("F2")
                })
                .ToList();
        }

        private async Task LoadCustomerOrdersReport(ReportsViewModel model)
        {
            var customerOrders = await db.customers
                .Select(c => new
                {
                    CustomerName = c.first_name + " " + c.last_name,
                    Email = c.email,
                    TotalOrders = c.orders.Count,
                    TotalSpent = c.orders.Sum(o => o.order_items.Sum(oi => oi.quantity * oi.list_price * (1 - oi.discount))),
                    LastOrderDate = c.orders.Max(o => (DateTime?)o.order_date)
                })
                .OrderByDescending(c => c.TotalSpent)
                .Take(15)
                .ToListAsync();

            model.ChartLabels = customerOrders.Select(c => c.CustomerName).ToList();
            model.ChartData = customerOrders.Select(c => (double)c.TotalSpent).ToList();

            model.TableHeaders = new List<string> { "Customer Name", "Email", "Total Orders", "Total Spent", "Last Order" };
            model.TableRows = customerOrders
                .Select(c => new List<string>
                {
                    c.CustomerName,
                    c.Email,
                    c.TotalOrders.ToString(),
                    "R " + c.TotalSpent.ToString("F2"),
                    c.LastOrderDate?.ToString("yyyy-MM-dd") ?? "-"
                })
                .ToList();
        }

        private async Task LoadSalesReport(ReportsViewModel model)
        {
            var startDate = DateTime.Now.AddMonths(-11);
            var monthlySales = await db.orders
                .Where(o => o.order_status == 4 && o.order_date >= startDate)
                .GroupBy(o => new { Year = o.order_date.Year, Month = o.order_date.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalSales = g.Sum(o => o.order_items.Sum(oi => oi.quantity * oi.list_price * (1 - oi.discount)))
                })
                .OrderBy(x => x.Year).ThenBy(x => x.Month)
                .ToListAsync();

            var allMonths = new List<dynamic>();
            for (int i = 0; i < 12; i++)
            {
                var date = DateTime.Now.AddMonths(-i);
                var monthData = monthlySales.FirstOrDefault(m => m.Year == date.Year && m.Month == date.Month);
                allMonths.Insert(0, new
                {
                    Year = date.Year,
                    Month = date.Month,
                    TotalSales = monthData?.TotalSales ?? 0,
                    MonthName = date.ToString("MMM yyyy")
                });
            }

            
            model.ChartData = allMonths.Select(m => (double)m.TotalSales).ToList();

            model.TableHeaders = new List<string> { "Order ID", "Customer", "Staff", "Amount", "Date" };
            model.TableRows = await db.orders
                .Include(o => o.customer)
                .Include(o => o.staff)
                .Where(o => o.order_status == 4)
                .OrderByDescending(o => o.order_date)
                .Take(20)
                .Select(o => new List<string>
                {
                    o.order_id.ToString(),
                    o.customer.first_name + " " + o.customer.last_name,
                    o.staff.first_name + " " + o.staff.last_name,
                    "R " + o.order_items.Sum(oi => oi.quantity * oi.list_price * (1 - oi.discount)).ToString("F2"),
                    o.order_date.ToString("yyyy-MM-dd")
                })
                .ToListAsync();
        }

        private async Task LoadProductSalesReport(ReportsViewModel model)
        {
            var productSales = await db.products
                .Select(p => new
                {
                    ProductName = p.product_name,
                    Brand = p.brand.brand_name,
                    Category = p.category.category_name,
                    Price = p.list_price,
                    UnitsSold = p.order_items.Sum(oi => (int?)oi.quantity) ?? 0,
                    Revenue = p.order_items.Sum(oi => (decimal?)(oi.quantity * oi.list_price * (1 - oi.discount))) ?? 0
                })
                .OrderByDescending(p => p.UnitsSold)
                .Take(15)
                .ToListAsync();

            model.ChartLabels = productSales.Select(p => p.ProductName).ToList();
            model.ChartData = productSales.Select(p => (double)p.UnitsSold).ToList();
            model.TableHeaders = new List<string> { "Product", "Brand", "Category", "Price", "Units Sold", "Revenue" };
            model.TableRows = productSales
                .Select(p => new List<string>
                {
                    p.ProductName,
                    p.Brand,
                    p.Category,
                    "R " + p.Price.ToString("F2"),
                    p.UnitsSold.ToString(),
                    "R " + p.Revenue.ToString("F2")
                })
                .ToList();
        }

        private async Task<byte[]> GenerateReportFileAsync(ReportsViewModel model)
        {
            using (var memoryStream = new MemoryStream())
            {
                var document = new Document();
                PdfWriter.GetInstance(document, memoryStream);
                document.Open();

                var title = new Paragraph($"{model.SelectedReportType.ToUpper()} REPORT", new Font(Font.FontFamily.HELVETICA, 18, Font.BOLD))
                {
                    Alignment = Element.ALIGN_CENTER
                };
                document.Add(title);
                document.Add(new Paragraph($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}"));
                if (!string.IsNullOrEmpty(model.Description))
                    document.Add(new Paragraph(model.Description, new Font(Font.FontFamily.HELVETICA, 10, Font.ITALIC)));
                document.Add(new Paragraph(" "));

                await LoadReportDataAsync(model);

                var table = new PdfPTable(model.TableHeaders.Count);
                foreach (var header in model.TableHeaders)
                    table.AddCell(new PdfPCell(new Phrase(header)) { BackgroundColor = new BaseColor(230, 230, 250) });

                foreach (var row in model.TableRows)
                    foreach (var cell in row)
                        table.AddCell(cell);

                document.Add(table);
                document.Close();

                var fileBytes = memoryStream.ToArray();

                // Save to archive
                var archive = (List<SavedReport>)(Session["ReportArchive"] ?? new List<SavedReport>());
                archive.Insert(0, new SavedReport
                {
                    FileName = model.FileName,
                    FileType = "PDF",
                    GeneratedDate = DateTime.Now,
                    Description = model.Description,
                    ReportType = model.SelectedReportType,
                    FileBytes = fileBytes
                });
                Session["ReportArchive"] = archive;

                return fileBytes;
            }
        }
    }
}