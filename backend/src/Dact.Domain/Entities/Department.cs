using Dact.Domain;
namespace Dact.Domain.Entities;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DepartmentType Type { get; set; }
    public List<User> Users { get; set; } = new();
}
