using MenuBoard.Data;

namespace MenuBoard.Services;

public class OrderCodeService
{
    private readonly AppDbContext _db;
    public OrderCodeService(AppDbContext db) => _db = db;

    public string Next()
    {
        var last = _db.Orders.OrderByDescending(o => o.Id).FirstOrDefault();
        int next = last is null ? 1001 : 1001 + last.Id;
        string code;
        do { code = $"MB-{next++}"; }
        while (_db.Orders.Any(o => o.Code == code));
        return code;
    }
}