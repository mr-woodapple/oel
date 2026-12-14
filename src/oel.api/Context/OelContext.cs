using Microsoft.EntityFrameworkCore;
using Oel.Api.Models;

namespace Oel.Api.Context;

public class OelContext(DbContextOptions<OelContext> options) : DbContext(options)
{
    public DbSet<Beer> Beers { get; set; } = default!;
    public DbSet<BeerLog> BeerLogs { get; set; } = default!;
    public DbSet<PhotoAsset> Photos { get; set; } = default!;
    public DbSet<PhotoVariant> PhotoVariants { get; set; } = default!;
    public DbSet<PhotoJobState> PhotoJobs { get; set; } = default!;
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Beer>()
            .Property(beer => beer.CountryCode)
            .HasMaxLength(2)
            .IsUnicode(false);

        modelBuilder.Entity<Beer>()
            .Property(beer => beer.PhotoContentType)
            .HasMaxLength(50);

        modelBuilder.Entity<BeerLog>()
            .Property(beerLog => beerLog.PhotoContentType)
            .HasMaxLength(50);

        modelBuilder.Entity<PhotoAsset>().HasIndex(photo => photo.UploadedAt);
        modelBuilder.Entity<PhotoVariant>().HasKey(variant => new { variant.PhotoAssetId, variant.Size });
        modelBuilder.Entity<PhotoVariant>().Property(variant => variant.Size).HasMaxLength(16);
        modelBuilder.Entity<PhotoVariant>().Property(variant => variant.ContentType).HasMaxLength(50);
        modelBuilder.Entity<PhotoAsset>().HasMany(photo => photo.Variants).WithOne()
            .HasForeignKey(variant => variant.PhotoAssetId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Beer>().HasOne<PhotoAsset>().WithMany()
            .HasForeignKey(beer => beer.PhotoId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BeerLog>().HasOne<PhotoAsset>().WithMany()
            .HasForeignKey(log => log.PhotoId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PhotoJobState>().HasKey(job => job.Name);
        modelBuilder.Entity<PhotoJobState>().Property(job => job.Name).HasMaxLength(50);
    }
}
