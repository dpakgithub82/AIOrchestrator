namespace EnterpriseAI.Services
{
    /// <summary>Cheap token estimate (~4 chars/token) used for budgets when the provider does not report usage.</summary>
    public static class TokenEstimator
    {
        public static int Estimate(string text)
        {
            return string.IsNullOrEmpty(text) ? 0 : (text.Length + 3) / 4;
        }
    }
}
