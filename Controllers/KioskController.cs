using Microsoft.AspNetCore.Mvc;
using MenuBoard.Data;
using MenuBoard.Models;
using MenuBoard.Services;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace MenuBoard.Controllers;

public class KioskController : Controller
{
    private readonly AppDbContext _db;
    private readonly OrderCodeService _codes;
    
    public KioskController(AppDbContext db, OrderCodeService codes)
    { _db = db; _codes = codes; }

    public IActionResult Index()
    {
        // NEW: Check if the Admin has closed the Kiosk
        var settings = _db.AppSettings.FirstOrDefault();
        if (settings != null && settings.KioskStatus == "Closed")
        {
            return View("Closed"); // Returns Views/Kiosk/Closed.cshtml
        }

        var items = _db.MenuItems.OrderByDescending(i => i.IsFeatured).ToList();
        return View(items);
    }

    // The Live Queue Board
    public IActionResult Board()
    {
        var pendingOrders = _db.Orders
            .Where(o => o.Status == OrderStatus.Pending)
            .OrderBy(o => o.CreatedAt)
            .Take(5)
            .ToList();
        return View(pendingOrders);
    }

    public record CartLine(int Id, int Qty);
    public record OrderPayload(string OrderType, string PaymentMethod, List<CartLine> Cart);

    [HttpPost]
    public IActionResult PlaceOrder([FromBody] OrderPayload payload)
    {
        // Security check: Block orders if Kiosk is closed
        var settings = _db.AppSettings.FirstOrDefault();
        if (settings != null && settings.KioskStatus == "Closed")
        {
            return BadRequest("The kiosk is currently closed.");
        }

        if (payload.Cart is null || payload.Cart.Count == 0) return BadRequest("Empty cart");

        var ids = payload.Cart.Select(c => c.Id).ToList();
        var dbItems = _db.MenuItems.Where(m => ids.Contains(m.Id)).ToList();

        var order = new Order { 
            Code = _codes.Next(),
            OrderType = payload.OrderType,
            PaymentMethod = payload.PaymentMethod
        };
        
        foreach (var line in payload.Cart)
        {
            var mi = dbItems.First(m => m.Id == line.Id);
            
            if (mi.Stock >= line.Qty)
            {
                mi.Stock -= line.Qty;
                if (mi.Stock == 0) mi.Status = ItemStatus.SoldOut;
                else if (mi.Stock < 5) mi.Status = ItemStatus.LowStock;
            }
            else
            {
                return BadRequest($"Not enough stock for {mi.Name}. Only {mi.Stock} left.");
            }

            order.Items.Add(new OrderItem { MenuItemId = mi.Id, ItemName = mi.Name, UnitPrice = mi.Price, Quantity = line.Qty });
        }
        order.Total = order.Items.Sum(i => i.UnitPrice * i.Quantity);

        _db.Orders.Add(order);
        _db.AuditLogs.Add(new AuditLog { Action = "PRE-ORDER", Details = $"{order.Code} ({order.OrderType} / {order.PaymentMethod}) • ₱{order.Total:F2}" });
        _db.SaveChanges();

        return Ok(new { code = order.Code, total = order.Total });
    }
}