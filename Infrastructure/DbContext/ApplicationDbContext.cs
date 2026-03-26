using Microsoft.EntityFrameworkCore;
using ServerManager.Domain.Entities;
using ServerManager.Domain.Enums;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace ServerManager.Infrastructure.DbContext;

public class ApplicationDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public DbSet<Server> Servers { get; set; }

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Server>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.OS)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.MemoryGb)
                .IsRequired();

            entity.Property(e => e.DiskGb)
                .IsRequired();

            entity.Property(e => e.CpuCores)
                .IsRequired();

            entity.Property(e => e.Status)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(e => e.RowVersion)
                .IsRowVersion()
                .HasConversion<byte[]>();

            // Индексы для поиска
            entity.HasIndex(e => new { e.Status, e.OS, e.MemoryGb, e.DiskGb, e.CpuCores })
                .HasDatabaseName("IX_Servers_Search");

            entity.HasIndex(e => e.Status)
                .HasDatabaseName("IX_Servers_Status");
        });
    }
}