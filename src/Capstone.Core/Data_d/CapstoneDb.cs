using Capstone.Core.Data_d;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Capstone.Core.Data_d;

/// <summary>The two tables and the relationship between them. A DbContext is a unit of work, not a connection to keep.</summary>
public sealed class CapstoneDb(DbContextOptions<CapstoneDb> options) : DbContext(options)
{
    public DbSet<GameRow> Games => Set<GameRow>();
    public DbSet<DeveloperRow> Developers => Set<DeveloperRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DeveloperRow>(developer =>
        {
            developer.ToTable("Developers");
            developer.HasKey(d => d.Position);
            developer.Property(d => d.Name).IsRequired();
            developer.HasIndex(d => d.Name).IsUnique();
        });

        modelBuilder.Entity<GameRow>(game =>
        {
            game.ToTable("Games");
            game.HasKey(g => g.Position);

            // Say what can't be NULL out loud: the migration is written from this, and the C# types alone are easy to misread.
            game.Property(g => g.Id).IsRequired();
            game.Property(g => g.Title).IsRequired();
            game.Property(g => g.DeveloperName).IsRequired();
            game.Property(g => g.Genre).IsRequired();
            game.HasIndex(g => g.Id).IsUnique();

            // Names in the file ("Backlog"), not numbers: a person opening the database can read it.
            game.Property(g => g.Platform).HasConversion<string>();
            game.Property(g => g.Status).HasConversion<string>();

            // One developer, many games. The game holds the key, and the key may be empty.
            // SetNull: removing a developer keeps their games, with no developer. The database does it, whether
            // or not EF Core has the rows loaded, which is why it is in the migration and not only in C#.
            game.HasOne(g => g.Developer)
                .WithMany(d => d.Games)
                .HasForeignKey(g => g.DeveloperPosition)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}

/// <summary>
/// Lets `dotnet ef migrations add` create a CapstoneDb without starting a program.
/// It never touches a real database: the file name below is only a placeholder.
/// </summary>
public sealed class CapstoneDbFactory : IDesignTimeDbContextFactory<CapstoneDb>
{
    public CapstoneDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CapstoneDb>().UseSqlite("Data Source=design-time.db").Options);
}