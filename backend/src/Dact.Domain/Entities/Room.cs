namespace Dact.Domain.Entities;

public class Room
{
    public int Id { get; set; }
    public int FloorId { get; set; }
    public Floor Floor { get; set; } = null!;
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string QrCode { get; set; } = Guid.NewGuid().ToString("N");
}
