namespace SpaceMeteorDodge.Models
{
    public class FruitType
    {
        public string Name { get; set; }           // örnek: "Apple", "Banana"
        public string Image { get; set; }          // Normal görsel
        public string RottenImage { get; set; }    // Çürük versiyonu varsa
        public int Point { get; set; }             // Skor
        public double Speed { get; set; }          // Düşme hızı
        public double SpawnProbability { get; set; } // Olasılık (0-1)
        public bool IsGolden { get; set; }         // Altın elma vb.
        public bool IsRotten { get; set; }         // Çürük meyve
    }
}

