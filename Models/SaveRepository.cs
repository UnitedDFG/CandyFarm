using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CandyFarm.Data;
using Microsoft.Data.Sqlite;

namespace CandyFarm.Models;

// Работа с базой SQLite через Entity Framework Core (ТЗ: сохранения и результаты игр в SQLite)
// Состояние игры (GameSaveData) хранится одной JSON-строкой в таблице Saves
public static class SaveRepository
{
    // Файл, куда пишутся результаты завершённых игр (победа или банкротство)
    public static string ResultsDbPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CandyFarm", "results.db");

    public static void AddResult(GameResult result)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ResultsDbPath)!);
        using (var db = OpenDb(ResultsDbPath))
        {
            db.GameResults.Add(result);
            db.SaveChanges();
        }
        SqliteConnection.ClearAllPools();
    }

    public static List<GameResult> GetResults()
    {
        if (!File.Exists(ResultsDbPath))
            return new List<GameResult>();

        List<GameResult> list;
        using (var db = OpenDb(ResultsDbPath))
        {
            list = db.GameResults.ToList();
        }
        SqliteConnection.ClearAllPools();

        // новые результаты сверху
        list.Reverse();
        return list;
    }

    public static void Save(string dbPath, GameSaveData data)
    {
        using (var db = OpenDb(dbPath))
        {
            var record = db.Saves.Find(1);
            if (record == null)
            {
                record = new SaveRecord { Id = 1 };
                db.Saves.Add(record);
            }
            record.Payload = JsonSerializer.Serialize(data);
            record.SavedAtUtc = DateTime.UtcNow;
            db.SaveChanges();
        }
        SqliteConnection.ClearAllPools();
    }

    public static GameSaveData? Load(string dbPath)
    {
        if (!File.Exists(dbPath))
            throw new FileNotFoundException("Файл сохранения не найден.", dbPath);

        SaveRecord? record;
        using (var db = OpenDb(dbPath))
        {
            record = db.Saves.Find(1);
        }
        SqliteConnection.ClearAllPools();

        if (record == null)
            return null;
        return JsonSerializer.Deserialize<GameSaveData>(record.Payload);
    }

    // Открывает базу, при первом обращении создаёт таблицы
    private static CandyFarmContext OpenDb(string dbPath)
    {
        var db = new CandyFarmContext(dbPath);
        db.Database.EnsureCreated();
        return db;
    }
}
