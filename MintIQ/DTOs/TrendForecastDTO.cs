namespace MintIQ.DTOs
{
    public class TrendForecastDTO
    {
        // Абсолютна зміна в ціні (грн)
        public float Delta { get; set; }

        // Відсоткова зміна (наприклад, +5.23%)
        public float Percent { get; set; }

        // Текстовий опис тренду ("Ймовірне зростання" / "Падіння" / "Стабільність")
        public string Description { get; set; }
    }
}
