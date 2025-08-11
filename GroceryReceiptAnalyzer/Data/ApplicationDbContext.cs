using GroceryReceiptAnalyzer.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace GroceryReceiptAnalyzer.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Receipt> Receipts { get; set; }
        public DbSet<ReceiptItem> ReceiptItems { get; set; }
        public DbSet<Store> Stores { get; set; }
        public DbSet<PriceHistory> PriceHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Receipt configuration
            modelBuilder.Entity<Receipt>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Total).HasPrecision(18, 2);
                entity.HasOne(e => e.Store)
                      .WithMany(s => s.Receipts)
                      .HasForeignKey(e => e.StoreId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => e.Date);
            });

            // ReceiptItem configuration
            modelBuilder.Entity<ReceiptItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Price).HasPrecision(18, 2);
                entity.HasOne(e => e.Receipt)
                      .WithMany(r => r.Items)
                      .HasForeignKey(e => e.ReceiptId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasIndex(e => e.Name);
                entity.HasIndex(e => e.Category);
            });

            // Store configuration
            modelBuilder.Entity<Store>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Name).IsUnique();
            });

            // PriceHistory configuration
            modelBuilder.Entity<PriceHistory>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Price).HasPrecision(18, 2);
                entity.HasOne(e => e.Store)
                      .WithMany(s => s.PriceHistories)
                      .HasForeignKey(e => e.StoreId)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(e => new { e.ItemName, e.Date });
            });

            // Seed data
            modelBuilder.Entity<Store>().HasData(
                new Store { Id = 1, Name = "Walmart", Address = "123 Main St" },
                new Store { Id = 2, Name = "Target", Address = "456 Oak Ave" },
                new Store { Id = 3, Name = "Kroger", Address = "789 Pine St" },
                new Store { Id = 4, Name = "Safeway", Address = "321 Elm St" }
            );
        }
    }
}
