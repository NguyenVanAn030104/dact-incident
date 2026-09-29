namespace Dact.Domain.Entities;

public class Floor
{
    public int Id { get; set; }
    public int BuildingId { get; set; }
    public Building Building { get; set; } = null!;
    public int Number { get; set; }
    public List<Room> Rooms { get; set; } = new();
}