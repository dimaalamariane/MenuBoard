using System.ComponentModel.DataAnnotations;

namespace MenuBoard.Models;

public class AppSettings
{
    [Key]
    public int Id { get; set; }
    
    // "Open" or "Closed"
    public string KioskStatus { get; set; } = "Open"; 
}