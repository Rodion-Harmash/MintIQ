namespace MintIQ.Utils
{
    public static class UkrainianDeclensionHelper
    {
        public static string DeclineCurrency(decimal nominal, string currency)
        {
            int n = (int)nominal;
            string baseWord = currency.ToLower();

            string suffix = baseWord switch
            {
                "гривня" => GetSuffix(n, "гривня", "гривні", "гривень"),
                "карбованець" => GetSuffix(n, "карбованець", "карбованці", "карбованців"),
                _ => currency
            };

            return suffix;
        }

        private static string GetSuffix(int value, string one, string few, string many)
        {
            int n = value % 100;
            if (n >= 11 && n <= 19) return many;

            switch (n % 10)
            {
                case 1: return one;
                case 2:
                case 3:
                case 4: return few;
                default: return many;
            }
        }
    }
}
