namespace AITokenSaver.Core.Context
{
    public class TokenBudget
    {
        public int Total { get; }
        public int Available { get; }
        public int Used { get; private set; }
        public int Remaining => Available - Used;
        public bool IsFull => Used >= Available;

        public TokenBudget(int total, double bufferRatio = 0.12)
        {
            Total = total;
            Available = (int)(total * (1.0 - bufferRatio));
            Used = 0;
        }

        public static int CountTokens(string text)
        {
            return Math.Max(1, text.Length / 4);
        }

        public bool Consume(string text)
        {
            var tokens = CountTokens(text);
            if (Used + tokens > Available)
                return false;
            Used += tokens;
            return true;
        }

        public bool Fits(string text) => CountTokens(text) <= Remaining;

        public double Utilization => Available > 0 ? (double)Used / Available : 0.0;
    }
}