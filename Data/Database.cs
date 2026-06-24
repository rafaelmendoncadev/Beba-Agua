using SQLite;
using Beba_Agua.Models;

namespace Beba_Agua.Data
{
    public class Database
    {
        private readonly SQLiteAsyncConnection _database;
        private static Database? _instance;

        public static Database Instance
        {
            get
            {
                if (_instance == null)
                    throw new InvalidOperationException("Database not initialized. Call InitializeAsync first.");
                return _instance;
            }
        }

        public static string GetDatabasePath() =>
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "beba_agua.db3");

        public static async Task InitializeAsync(string dbPath)
        {
            if (_instance != null) return;
            _instance = new Database(dbPath);
            await _instance._database.CreateTableAsync<WaterLog>();
            await _instance._database.CreateTableAsync<CupSize>();
            await _instance._database.CreateTableAsync<UserSettings>();
            await _instance.MigrateSettingsAsync();
            await _instance.SeedDefaultsAsync();
        }

        private Database(string dbPath)
        {
            _database = new SQLiteAsyncConnection(dbPath);
        }

        private async Task MigrateSettingsAsync()
        {
            var columns = new[]
            {
                ("ReminderStartHour", "8"),
                ("ReminderStartMinute", "0"),
                ("ReminderEndHour", "22"),
                ("ReminderEndMinute", "0"),
                ("PreferredCupSizeId", "0")
            };

            foreach (var (column, defaultValue) in columns)
            {
                try
                {
                    await _database.ExecuteAsync(
                        $"ALTER TABLE UserSettings ADD COLUMN {column} INTEGER NOT NULL DEFAULT {defaultValue}");
                }
                catch (SQLiteException)
                {
                    // Column already exists.
                }
            }
        }

        private async Task SeedDefaultsAsync()
        {
            var settings = await _database.Table<UserSettings>().FirstOrDefaultAsync();
            if (settings == null)
            {
                settings = new UserSettings
                {
                    DailyGoalMl = 2000,
                    ReminderEnabled = true,
                    ReminderIntervalMinutes = 60,
                    ReminderStartHour = 8,
                    ReminderStartMinute = 0,
                    ReminderEndHour = 22,
                    ReminderEndMinute = 0
                };
                await _database.InsertAsync(settings);
            }

            var cupCount = await _database.Table<CupSize>().CountAsync();
            if (cupCount == 0)
            {
                var defaults = new List<CupSize>
                {
                    new() { Name = "Copo pequeno", AmountMl = 150, IconRes = "ic_water_drop" },
                    new() { Name = "Copo médio", AmountMl = 250, IconRes = "ic_water_drop" },
                    new() { Name = "Garrafa", AmountMl = 500, IconRes = "ic_water_drop" },
                    new() { Name = "Litro", AmountMl = 1000, IconRes = "ic_water_drop" }
                };
                await _database.InsertAllAsync(defaults);
            }

            if (settings.PreferredCupSizeId == 0)
            {
                var defaultCup = await _database.Table<CupSize>()
                    .Where(c => c.AmountMl == 250)
                    .FirstOrDefaultAsync()
                    ?? await _database.Table<CupSize>().FirstOrDefaultAsync();

                if (defaultCup != null)
                {
                    settings.PreferredCupSizeId = defaultCup.Id;
                    await _database.UpdateAsync(settings);
                }
            }
        }

        public async Task<List<WaterLog>> GetTodayLogsAsync()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            return await _database.Table<WaterLog>()
                .Where(w => w.Timestamp >= today && w.Timestamp < tomorrow)
                .OrderByDescending(w => w.Timestamp)
                .ToListAsync();
        }

        public async Task<int> GetTodayTotalMlAsync()
        {
            var logs = await GetTodayLogsAsync();
            return logs.Sum(w => w.AmountMl);
        }

        public async Task<int> GetTotalMlForDateAsync(DateTime date)
        {
            var tomorrow = date.AddDays(1);
            var logs = await _database.Table<WaterLog>()
                .Where(w => w.Timestamp >= date && w.Timestamp < tomorrow)
                .ToListAsync();
            return logs.Sum(w => w.AmountMl);
        }

        public async Task<Dictionary<DateTime, int>> GetDailyTotalsAsync(int days)
        {
            var result = new Dictionary<DateTime, int>();
            var today = DateTime.Today;

            for (int i = 0; i < days; i++)
            {
                var date = today.AddDays(-i);
                var total = await GetTotalMlForDateAsync(date);
                result[date] = total;
            }

            return result;
        }

        public Task<int> InsertWaterLogAsync(WaterLog log)
        {
            return _database.InsertAsync(log);
        }

        public Task<int> DeleteWaterLogAsync(WaterLog log)
        {
            return _database.DeleteAsync(log);
        }

        public Task<List<CupSize>> GetCupSizesAsync()
        {
            return _database.Table<CupSize>().ToListAsync();
        }

        public Task<int> InsertCupSizeAsync(CupSize cup)
        {
            return _database.InsertAsync(cup);
        }

        public Task<int> UpdateCupSizeAsync(CupSize cup)
        {
            return _database.UpdateAsync(cup);
        }

        public Task<int> DeleteCupSizeAsync(CupSize cup)
        {
            return _database.DeleteAsync(cup);
        }

        public Task<UserSettings> GetSettingsAsync()
        {
            return _database.Table<UserSettings>().FirstAsync();
        }

        public Task<int> UpdateSettingsAsync(UserSettings settings)
        {
            return _database.UpdateAsync(settings);
        }

        public async Task<int> GetPreferredCupMlAsync(UserSettings settings)
        {
            if (settings.PreferredCupSizeId > 0)
            {
                var cup = await _database.Table<CupSize>()
                    .Where(c => c.Id == settings.PreferredCupSizeId)
                    .FirstOrDefaultAsync();
                if (cup != null)
                    return cup.AmountMl;
            }

            var cups = await GetCupSizesAsync();
            if (cups.Count > 0)
                return cups.OrderBy(c => c.AmountMl).First().AmountMl;

            return 250;
        }
    }
}
