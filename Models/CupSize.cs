using SQLite;

namespace Beba_Agua.Models
{
    public class CupSize
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int AmountMl { get; set; }

        public string IconRes { get; set; } = "ic_water_drop";
    }
}
