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
    public class HomeController : Controller
    {
        private BikeStoresEntities db = new BikeStoresEntities();

        public async Task<ActionResult> Index(int? brandId, int? categoryId)
        {
            try
            {
                // Disable proxy creation
                db.Configuration.ProxyCreationEnabled = false;
                db.Configuration.LazyLoadingEnabled = false;

                // Test database connection first
                var testStaff = await db.staffs.AsNoTracking().FirstOrDefaultAsync();
                if (testStaff == null)
                {
                    ViewBag.Error = "Database connection issue: No staff records found";
                    return View(new HomeViewModel());
                }

                // Get products with filtering
                var productsQuery = db.products
                    .Include(p => p.brand)
                    .Include(p => p.category)
                    .AsNoTracking()
                    .AsQueryable();

                // Apply filters 
                if (brandId.HasValue && brandId > 0)
                    productsQuery = productsQuery.Where(p => p.brand_id == brandId);

                if (categoryId.HasValue && categoryId > 0)
                    productsQuery = productsQuery.Where(p => p.category_id == categoryId);

                var viewModel = new HomeViewModel
                {
                    // Get basic data without complex includes first
                    StaffList = await db.staffs
                        .Include(s => s.store)
                        .AsNoTracking()
                        .Take(10)
                        .ToListAsync(),
                    CustomerList = await db.customers
                        .AsNoTracking()
                        .Take(10)
                        .ToListAsync(),
                    ProductList = await productsQuery
                        .Take(10)
                        .ToListAsync(),
                    Brands = await db.brands
                        .AsNoTracking()
                        .ToListAsync(),
                    Categories = await db.categories
                        .AsNoTracking()
                        .ToListAsync()
                };

                // Pass filter values to view
                ViewBag.SelectedBrandId = brandId;
                ViewBag.SelectedCategoryId = categoryId;

                return View(viewModel);
            }
            catch (Exception ex)
            {
                // Return empty viewmodel on error
                ViewBag.Error = $"Database error: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"HomeController Error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");

                var emptyViewModel = new HomeViewModel
                {
                    StaffList = new List<staff>(),
                    CustomerList = new List<customer>(),
                    ProductList = new List<product>(),
                    Brands = new List<brand>(),
                    Categories = new List<category>()
                };
                return View(emptyViewModel);
            }
        }

        // Staff Creation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateStaff(staff staff)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    staff.active = 1;
                    db.staffs.Add(staff);
                    await db.SaveChangesAsync(); 
                    TempData["SuccessMessage"] = "Staff member created successfully!";
                    return RedirectToAction("Index");
                }

                TempData["ErrorMessage"] = "Please check the form for errors.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error creating staff: " + ex.Message;
                return RedirectToAction("Index");
            }
        }


        // Customer Creation
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateCustomer(customer customer)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    db.customers.Add(customer);
                    await db.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Customer created successfully!";
                    return RedirectToAction("Index");
                }

                TempData["ErrorMessage"] = "Please check the form for errors.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error creating customer: " + ex.Message;
                return RedirectToAction("Index");
            }
        }


        [HttpPost]
        public async Task<ActionResult> FilterProducts(int? brandId, int? categoryId)
        {
            try
            {
                // Disable proxy creation for this method too
                db.Configuration.ProxyCreationEnabled = false;
                db.Configuration.LazyLoadingEnabled = false;

                var products = db.products
                    .Include(p => p.brand)
                    .Include(p => p.category)
                    .AsNoTracking()
                    .AsQueryable();

                if (brandId.HasValue)
                    products = products.Where(p => p.brand_id == brandId);
                if (categoryId.HasValue)
                    products = products.Where(p => p.category_id == categoryId);

                var filteredProducts = await products.Take(20).ToListAsync();
                return PartialView("_ProductList", filteredProducts);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FilterProducts Error: {ex.Message}");
                return PartialView("_ProductList", new List<product>());
            }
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