using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Capstone.Core.Data;

/// <summary>
/// The music library's database: two tables, Albums and Tracks, and one one-to-many relationship.
/// One album, many tracks; one track, one album or none.
/// </summary>
public sealed class CapstoneDb(DbContextOptions<CapstoneDb> options) : DbContext(options)
{
    public DbSet<AlbumRow> Albums => Set<AlbumRow>();
    public DbSet<TrackRow> Tracks => Set<TrackRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AlbumRow>(album =>
        {
            album.ToTable("Albums");
            album.HasKey(a => a.Position);
            album.Property(a => a.Name).IsRequired();
            album.HasIndex(a => a.Name).IsUnique();   // the database refuses a second album with the same name too
        });

        model.Entity<TrackRow>(track =>
        {
            track.ToTable("Tracks");
            track.HasKey(t => t.Position);
            track.Property(t => t.Id).IsRequired();
            track.HasIndex(t => t.Id).IsUnique();
            track.Property(t => t.Kind).IsRequired();
            track.Property(t => t.Title).IsRequired();
            track.Property(t => t.Artist).IsRequired();
            track.Property(t => t.AlbumTitle).IsRequired();
            track.Property(t => t.AlbumArtist).IsRequired();
            track.Property(t => t.Genre).HasConversion<string>();   // "Rock", not 0, in the file

            /* The relationship. The track holds the key, so it points at one album.
             Optional key + SetNull: deleting an album keeps its tracks, as singles 
             and it is the database that does it, whether or not EF Core has the rows loaded.*/
            track.HasOne(t => t.Album)
                 .WithMany(a => a.Tracks)
                 .HasForeignKey(t => t.AlbumPosition)
                 .IsRequired(false)
                 .OnDelete(DeleteBehavior.SetNull);
        });
    }

    //A context for the database file at this path. Pooling is off, so closing the store lets go of the file.
    internal static CapstoneDb Connect(string path) =>
        new(new DbContextOptionsBuilder<CapstoneDb>().UseSqlite($"Data Source={path};Pooling=False").Options);
}
public sealed class CapstoneDbDesignTimeFactory : IDesignTimeDbContextFactory<CapstoneDb>
{
    public CapstoneDb CreateDbContext(string[] args) => CapstoneDb.Connect("design-time.db");
}
