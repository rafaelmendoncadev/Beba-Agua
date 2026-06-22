using SQLite;

namespace Beba_Agua.Models
{
    public class WaterLog
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public int AmountMl { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
