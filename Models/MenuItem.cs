using System.ComponentModel.DataAnnotations;

namespace MenuBoard.Models;

public class MenuItem
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(50)] public string Category { get; set; } = "Meals";
    [StringLength(300)] public string? Description { get; set; }
    [Range(0, 10000)] public decimal Price { get; set; }
    public int Stock { get; set; } = 50; 
    public ItemStatus Status { get; set; } = ItemStatus.Available;
    public bool IsFeatured { get; set; } = false;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}