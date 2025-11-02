using System;
using System.Collections.Generic;

namespace BikeStores_Website.Models.ViewModels
{
    public class HomeViewModel
    {
        public List<staff> StaffList { get; set; }
        public List<customer> CustomerList { get; set; }
        public List<product> ProductList { get; set; }
        public List<brand> Brands { get; set; }
        public List<category> Categories { get; set; }
    }

    public class MaintainViewModel
    {
        public List<staff> StaffList { get; set; }
        public List<customer> CustomerList { get; set; }
        public List<product> ProductList { get; set; }
        public List<OrderWithDetails> RecentOrders { get; set; }
    }

    

    public class OrderWithDetails
    {
        public int OrderId { get; set; }
        public string CustomerName { get; set; }
        public string StaffName { get; set; }
        public DateTime OrderDate { get; set; }
        public List<OrderItemDetail> Items { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class OrderItemDetail
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Discount { get; set; }
    }

    
    public class ReportsViewModel
    {
        // --- User selections ---
        public string SelectedReportType { get; set; }
        public string FileName { get; set; }
        public string Description { get; set; }

        // --- Chart Data ---
        public List<string> ChartLabels { get; set; }
        public List<double> ChartData { get; set; }

        // --- Table Data ---
        public List<string> TableHeaders { get; set; }
        public List<List<string>> TableRows { get; set; }

        // --- Archive ---
        public List<SavedReport> Archive { get; set; }

        
        public ReportsViewModel()
        {
            ChartLabels = new List<string>();
            ChartData = new List<double>();
            TableHeaders = new List<string>();
            TableRows = new List<List<string>>();
            Archive = new List<SavedReport>();
        }
    }

    // ReportsViewModel
    public class SavedReport
    {
        public string FileName { get; set; }
        public string FileType { get; set; }
        public DateTime GeneratedDate { get; set; }
        public string Description { get; set; }
        public string ReportType { get; set; }

        
        public byte[] FileBytes { get; set; }
    }

}
