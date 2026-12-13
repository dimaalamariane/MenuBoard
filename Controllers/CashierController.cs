using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MenuBoard.Data;
using MenuBoard.Models;

namespace MenuBoard.Controllers;

public class CashierController : Controller
{
    private readonly AppDbContext _db;
    public CashierController(AppDbContext db) => _db = db;

    public IActionResult Index()
    {
        var recentOrders = _db.Orders
            .Where(o => o.Status == OrderStatus.Pending)
            .OrderByDescending(o => o.CreatedAt)
            .Take(5)
            .ToList();

        var today = DateTime.Today;
        ViewBag.TodaysSales = _db.Orders
            .Where(o => o.Status == OrderStatus.Confirmed && o.CreatedAt >= today)
            .Sum(o => (decimal?)o.Total) ?? 0;
            
        ViewBag.CompletedCount = _db.Orders
            .Count(o => o.Status == OrderStatus.Confirmed && o.CreatedAt >= today);

        return View(recentOrders);
    }

    public IActionResult Menu() => View(_db.MenuItems.OrderBy(i => i.Category).ToList());

    public IActionResult Activity() => View(_db.AuditLogs.OrderByDescending(a => a.When).Take(50).ToList());

    [HttpGet]
    public async Task<IActionResult> Verify(string code)
    {
        var order = await _db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Code.ToUpper() == code.Trim().ToUpper());
        
        if (order is null) return Json(new { found = false, message = "Order not found. Check the code and try again." });

        return Json(new {
            found = true, 
            code = order.Code, 
            status = order.Status.ToString(), 
            total = order.Total,
            createdAt = order.CreatedAt.ToString("g"), 
            voidReason = order.VoidReason, 
            voidedBy = order.VoidedBy,
            orderType = order.OrderType, 
            paymentMethod = order.PaymentMethod,
            items = order.Items.Select(i => new { name = i.ItemName, qty = i.Quantity, price = i.UnitPrice })
        });
    }

    [HttpPost]
    public async Task<IActionResult> Confirm(string code)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Code == code);
        if (order is null) return NotFound();
        
        order.Status = OrderStatus.Confirmed; // This removes it from the Board!
        _db.AuditLogs.Add(new AuditLog { Action = "CONFIRM ORDER", Details = $"{order.Code} • ₱{order.Total:F2}" });
        await _db.SaveChangesAsync();
        return Ok();
    }

    [HttpPost]
    public async Task<IActionResult> Void(string code, string reason, string staff)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Code == code);
        if (order is null) return NotFound();
        
        order.Status = OrderStatus.Voided; // This also removes it from the Board
        order.VoidReason = reason;
        order.VoidedBy = staff;
        order.VoidedAt = DateTime.Now;

        _db.AuditLogs.Add(new AuditLog { Action = "VOID ORDER", Details = $"{order.Code} • {reason} • by {staff}" });
        await _db.SaveChangesAsync();
        return Ok();
    }
}