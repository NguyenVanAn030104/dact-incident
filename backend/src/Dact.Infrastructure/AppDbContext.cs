using Dact.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dact.Infrastructure;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Floor> Floors => Set<Floor>();
    public DbSet<Room> Rooms => Set<Room>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<User>().Property(u => u.Role).HasConversion<string>();
        b.Entity<Department>().Property(d => d.Type).HasConversion<string>();
        b.Entity<Building>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Room>().HasIndex(r => r.QrCode).IsUnique();
    }
}