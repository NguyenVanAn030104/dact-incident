namespace Dact.Domain.Entities;

public class Building
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public List<Floor> Floors { get; set; } = new();
}
