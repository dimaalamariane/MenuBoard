namespace MenuBoard.Models;

public class AuditLog
{
    public int Id { get; set; }
    public DateTime When { get; set; } = DateTime.Now;
    public string Who { get; set; } = "staff@dwcc";
    public string Action { get; set; } = "";
    public string Details { get; set; } = "";
}