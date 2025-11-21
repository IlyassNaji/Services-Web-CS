using CRUD1.Models;
using Microsoft.EntityFrameworkCore;

namespace CRUD1.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = default!;
        public DbSet<Progression> Progressions { get; set; } = default!;
        public DbSet<Item> Items { get; set; } = default!;
        public DbSet<InventoryEntry> Inventories { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .Property(u => u.Role)
                .HasConversion<int>();

            modelBuilder.Entity<User>()
                .HasMany(u => u.InventoryEntries)
                .WithOne(i => i.User)
                .HasForeignKey(i => i.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Progression>()
                .HasOne(p => p.User)
                .WithOne(u => u.Progression)
                .HasForeignKey<Progression>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Progression>()
                .HasIndex(p => p.UserId)
                .IsUnique();

            modelBuilder.Entity<InventoryEntry>()
                .HasIndex(i => new { i.UserId, i.ItemId })
                .IsUnique();

            modelBuilder.Entity<Item>()
                .Property(i => i.Name)
                .HasMaxLength(100);
        }
    }
}