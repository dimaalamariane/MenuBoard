using Microsoft.AspNetCore.Mvc;
using MenuBoard.Data;
using MenuBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace MenuBoard.Controllers;

public class AdminController : Controller
{
    private readonly AppDbContext _db;
    public AdminController(AppDbContext db) => _db = db;

    // 1. MENU Tab (Default)
    public IActionResult Index()
    {
        var items = _db.MenuItems.ToList();
        
        // Calculate Today's Sales
        var today = DateTime.Today;
        ViewBag.TodaysSales = _db.Orders
            .Where(o => o.Status == OrderStatus.Confirmed && o.CreatedAt >= today)
            .Sum(o => (decimal?)o.Total) ?? 0;

        ViewBag.CompletedCount = _db.Orders
            .Count(o => o.Status == OrderStatus.Confirmed && o.CreatedAt >= today);

        // NEW: Get Kiosk Status
        var settings = _db.AppSettings.FirstOrDefault();
        if (settings == null)
        {
            settings = new AppSettings { KioskStatus = "Open" };
            _db.AppSettings.Add(settings);
            _db.SaveChanges();
        }
        ViewBag.KioskStatus = settings.KioskStatus;

        return View(items);
    }

    // NEW: Toggle the Kiosk Status
    [HttpPost]
    public IActionResult ToggleKiosk()
    {
        var settings = _db.AppSettings.FirstOrDefault();
        if (settings != null)
        {
            settings.KioskStatus = settings.KioskStatus == "Open" ? "Closed" : "Open";
            _db.AuditLogs.Add(new AuditLog { Action = "KIOSK TOGGLE", Details = $"Kiosk set to {settings.KioskStatus}" });
            _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }

    // 2. ORDERS Tab
    public IActionResult Orders()
    {
        var orders = _db.Orders.Include(o => o.Items).OrderByDescending(o => o.CreatedAt).ToList();
        return View(orders);
    }

    // 3. ACTIVITY Tab (Audit Log)
    public IActionResult Activity()
    {
        var logs = _db.AuditLogs.OrderByDescending(a => a.When).Take(100).ToList();
        return View(logs);
    }
    
    // Fallback for the old AuditLog link
    public IActionResult AuditLog() => Activity();

    // 4. EDIT Item GET
    [HttpGet]
    public IActionResult EditItem(int id)
    {
        var item = _db.MenuItems.Find(id);
        if (item == null) return NotFound();
        return View(item);
    }

    // 5. EDIT Item POST (Save)
    [HttpPost]
    public IActionResult SaveItem(MenuItem item)
    {
        var dbItem = _db.MenuItems.Find(item.Id);
        if (dbItem != null)
        {
            dbItem.Name = item.Name;
            dbItem.Category = item.Category;
            dbItem.Price = item.Price;
            dbItem.Description = item.Description;
            dbItem.Stock = item.Stock;
            dbItem.IsFeatured = item.IsFeatured;
            
            // Auto-update status based on stock
            if (item.Stock <= 0) dbItem.Status = ItemStatus.SoldOut;
            else if (item.Stock < 5) dbItem.Status = ItemStatus.LowStock;
            else dbItem.Status = item.Status;

            _db.AuditLogs.Add(new AuditLog { Action = "EDIT ITEM", Details = $"{dbItem.Name} updated" });
            _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }

    // 6. Update Status & Stock from Table
    [HttpPost]
    public IActionResult UpdateStatus(int id, ItemStatus status, int stock)
    {
        var item = _db.MenuItems.Find(id);
        if (item != null)
        {
            item.Stock = stock;
            
            if (stock <= 0) item.Status = ItemStatus.SoldOut;
            else if (stock < 5) item.Status = ItemStatus.LowStock;
            else item.Status = status;

            _db.AuditLogs.Add(new AuditLog { Action = "STATUS CHANGE", Details = $"{item.Name} set to {item.Status} ({stock} stock)" });
            _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }

    // 7. Add Item
    [HttpPost]
    public IActionResult AddItem(string name, string category, decimal price, string description, int stock)
    {
        var newItem = new MenuItem
        {
            Name = name, 
            Category = category, 
            Price = price, 
            Description = description,
            Stock = stock,
            Status = stock <= 0 ? ItemStatus.SoldOut : (stock < 5 ? ItemStatus.LowStock : ItemStatus.Available)
        };
        _db.MenuItems.Add(newItem);
        _db.AuditLogs.Add(new AuditLog { Action = "ADD ITEM", Details = $"{name} added at ₱{price} ({stock} stock)" });
        _db.SaveChanges();
        return RedirectToAction("Index");
    }

    // 8. Delete Item
    [HttpPost]
    public IActionResult DeleteItem(int id)
    {
        var item = _db.MenuItems.Find(id);
        if (item != null)
        {
            _db.MenuItems.Remove(item);
            _db.AuditLogs.Add(new AuditLog { Action = "DELETE ITEM", Details = $"{item.Name} was removed" });
            _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }

    // 9. Toggle Featured (Today's Special)
    [HttpPost]
    public IActionResult ToggleFeatured(int id)
    {
        var item = _db.MenuItems.Find(id);
        if (item != null)
        {
            item.IsFeatured = !item.IsFeatured;
            _db.AuditLogs.Add(new AuditLog { Action = "FEATURED TOGGLE", Details = $"{item.Name} featured status changed" });
            _db.SaveChanges();
        }
        return RedirectToAction("Index");
    }
}