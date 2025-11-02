using BikeStores_Website.Models;
using BikeStores_Website.Models.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace BikeStores_Website.Controllers
{
    public class MaintainController : Controller
    {
        private BikeStoresEntities db = new BikeStoresEntities();

        public async Task<ActionResult> Index(string searchTerm)
        {
            try
            {
                var staffQuery = db.staffs.Include(s => s.store).AsQueryable();
                var customerQuery = db.customers.AsQueryable();
                var productQuery = db.products.Include(p => p.brand).Include(p => p.category).AsQueryable();
                var ordersQuery = db.orders.AsQueryable();

                // Apply search filter if search term is provided
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    var lowerSearchTerm = searchTerm.ToLower();

                    staffQuery = staffQuery.Where(s =>
                        s.first_name.ToLower().Contains(lowerSearchTerm) ||
                        s.last_name.ToLower().Contains(lowerSearchTerm) ||
                        s.email.ToLower().Contains(lowerSearchTerm));

                    customerQuery = customerQuery.Where(c =>
                        c.first_name.ToLower().Contains(lowerSearchTerm) ||
                        c.last_name.ToLower().Contains(lowerSearchTerm) ||
                        c.email.ToLower().Contains(lowerSearchTerm));

                    productQuery = productQuery.Where(p =>
                        p.product_name.ToLower().Contains(lowerSearchTerm) ||
                        p.brand.brand_name.ToLower().Contains(lowerSearchTerm) ||
                        p.category.category_name.ToLower().Contains(lowerSearchTerm));

                    // Try to parse as order ID
                    if (int.TryParse(searchTerm, out int orderId))
                    {
                        ordersQuery = ordersQuery.Where(o => o.order_id == orderId);
                    }
                }

                var viewModel = new MaintainViewModel
                {
                    StaffList = await staffQuery.ToListAsync(),
                    CustomerList = await customerQuery.ToListAsync(),
                    ProductList = await productQuery.ToListAsync(),
                    RecentOrders = await ordersQuery
                        .Where(o => o.order_status == 4)
                        .OrderByDescending(o => o.order_date)
                        .Take(10)
                        .Select(o => new OrderWithDetails
                        {
                            OrderId = o.order_id,
                            CustomerName = o.customer.first_name + " " + o.customer.last_name,
                            StaffName = o.staff.first_name + " " + o.staff.last_name,
                            OrderDate = o.order_date,
                            TotalAmount = o.order_items.Sum(oi => oi.quantity * oi.list_price * (1 - oi.discount)),
                            Items = o.order_items.Select(oi => new OrderItemDetail
                            {
                                ProductName = oi.product.product_name,
                                Quantity = oi.quantity,
                                Price = oi.list_price,
                                Discount = oi.discount
                            }).ToList()
                        })
                        .ToListAsync()
                };

                ViewBag.SearchTerm = searchTerm;
                return View(viewModel);
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"Database error: {ex.Message}";
                return View(new MaintainViewModel
                {
                    StaffList = new List<staff>(),
                    CustomerList = new List<customer>(),
                    ProductList = new List<product>(),
                    RecentOrders = new List<OrderWithDetails>()
                });
            }
        }

        // Staff CRUD
        public ActionResult EditStaff(int id)
        {
            var staff = db.staffs.Include(s => s.store).FirstOrDefault(s => s.staff_id == id);
            if (staff == null)
            {
                return HttpNotFound();
            }

            ViewBag.Stores = new SelectList(db.stores, "store_id", "store_name", staff.store_id);
            return View(staff);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditStaff(staff staff)
        {
            if (ModelState.IsValid)
            {
                db.Entry(staff).State = EntityState.Modified;
                db.SaveChanges();
                TempData["SuccessMessage"] = "Staff updated successfully!";
                return RedirectToAction("Index");
            }

            ViewBag.Stores = new SelectList(db.stores, "store_id", "store_name", staff.store_id);
            return View(staff);
        }

        public ActionResult DeleteStaff(int id)
        {
            var staff = db.staffs.Include(s => s.store).FirstOrDefault(s => s.staff_id == id);
            if (staff == null)
            {
                return HttpNotFound();
            }
            return View(staff);
        }

        [HttpPost, ActionName("DeleteStaff")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteStaffConfirmed(int id)
        {
            var staff = db.staffs.Find(id);
            db.staffs.Remove(staff);
            db.SaveChanges();
            TempData["SuccessMessage"] = "Staff deleted successfully!";
            return RedirectToAction("Index");
        }

        // Customer CRUD
        public ActionResult EditCustomer(int id)
        {
            var customer = db.customers.Find(id);
            if (customer == null)
            {
                return HttpNotFound();
            }
            return View(customer);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditCustomer(customer customer)
        {
            if (ModelState.IsValid)
            {
                db.Entry(customer).State = EntityState.Modified;
                db.SaveChanges();
                TempData["SuccessMessage"] = "Customer updated successfully!";
                return RedirectToAction("Index");
            }
            return View(customer);
        }

        public ActionResult DeleteCustomer(int id)
        {
            var customer = db.customers.Find(id);
            if (customer == null)
            {
                return HttpNotFound();
            }
            return View(customer);
        }

        [HttpPost, ActionName("DeleteCustomer")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteCustomerConfirmed(int id)
        {
            var customer = db.customers.Find(id);
            db.customers.Remove(customer);
            db.SaveChanges();
            TempData["SuccessMessage"] = "Customer deleted successfully!";
            return RedirectToAction("Index");
        }

        // Product CRUD
        public ActionResult EditProduct(int id)
        {
            var product = db.products
                .Include(p => p.brand)
                .Include(p => p.category)
                .FirstOrDefault(p => p.product_id == id);

            if (product == null)
            {
                return HttpNotFound();
            }

            ViewBag.Brands = new SelectList(db.brands, "brand_id", "brand_name", product.brand_id);
            ViewBag.Categories = new SelectList(db.categories, "category_id", "category_name", product.category_id);

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProduct(product product)
        {
            if (ModelState.IsValid)
            {
                db.Entry(product).State = EntityState.Modified;
                db.SaveChanges();
                TempData["SuccessMessage"] = "Product updated successfully!";
                return RedirectToAction("Index");
            }

            ViewBag.Brands = new SelectList(db.brands, "brand_id", "brand_name", product.brand_id);
            ViewBag.Categories = new SelectList(db.categories, "category_id", "category_name", product.category_id);
            return View(product);
        }

        public ActionResult DeleteProduct(int id)
        {
            var product = db.products
                .Include(p => p.brand)
                .Include(p => p.category)
                .FirstOrDefault(p => p.product_id == id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return View(product);
        }

        [HttpPost, ActionName("DeleteProduct")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteProductConfirmed(int id)
        {
            var product = db.products.Find(id);
            db.products.Remove(product);
            db.SaveChanges();
            TempData["SuccessMessage"] = "Product deleted successfully!";
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}