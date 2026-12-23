using CandyFarm.Models;
using Microsoft.EntityFrameworkCore;

namespace CandyFarm.Data;

// Контекст Entity Framework Core для SQLite-файла
public class CandyFarmContext : DbContext
{
    private readonly string _dbPath;

    public DbSet<SaveRecord> Saves => Set<SaveRecord>();
    public DbSet<GameResult> GameResults => Set<GameResult>();

    public CandyFarmContext(string dbPath)
    {
        _dbPath = dbPath;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=" + _dbPath);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // сохранение всегда одна строка с Id = 1
        modelBuilder.Entity<SaveRecord>().Property(s => s.Id).ValueGeneratedNever();
    }
}
