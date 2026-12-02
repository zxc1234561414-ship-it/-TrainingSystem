
using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models.SSO;

namespace TrainingSystem.Models;

public class SsoDbContext : DbContext
{
    public SsoDbContext(
        DbContextOptions<SsoDbContext> options)
        : base(options)
    {
    }

    public DbSet<SsoDepartment> Departments => Set<SsoDepartment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SsoDepartment>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.ToTable("departments", "dbo");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Name).HasColumnName("name");
            entity.Property(e => e.ParentId).HasColumnName("parent_id");
            entity.Property(e => e.Code).HasColumnName("code");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
        });
    }
}
