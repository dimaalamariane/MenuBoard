using Microsoft.EntityFrameworkCore;
using MenuBoard.Data;
using MenuBoard.Services;
using MenuBoard.Models;

var builder = WebApplication.CreateBuilder(args);

// Connect to MySQL
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(builder.Configuration.GetConnectionString("Default"),
                 ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("Default"))));

builder.Services.AddScoped<OrderCodeService>();

var app = builder.Build();

// Create database and seed dummy data
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (!db.MenuItems.Any())
    {
        db.MenuItems.AddRange(
            new MenuItem { Name="Chicken Adobo Rice", Category="Meals", Price=65, Description="Classic adobo with rice", IsFeatured=true },
            new MenuItem { Name="Pork Sinigang", Category="Meals", Price=70, Description="Sour pork soup" },
            new MenuItem { Name="Lumpia Shanghai", Category="Snacks", Price=35, Description="6 pcs with dip" },
            new MenuItem { Name="Cheese Burger", Category="Snacks", Price=45, Description="Beef patty, cheese", IsFeatured=true },
            new MenuItem { Name="French Fries", Category="Snacks", Price=30, Description="Crispy fries", Status=ItemStatus.SoldOut },
            new MenuItem { Name="Iced Tea 16oz", Category="Beverages", Price=25 },
            new MenuItem { Name="Bottled Water", Category="Beverages", Price=15 }
        );
        db.SaveChanges();
    }
}

app.UseStaticFiles();
app.UseRouting();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Kiosk}/{action=Index}/{id?}");
app.Run();