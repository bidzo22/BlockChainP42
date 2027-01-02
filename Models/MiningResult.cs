namespace BlockChainP42.Models
{
    public class MiningResult
    {
        public long Attempts { get; set; }
        public TimeSpan Time { get; set; }

        public void Add(MiningResult other)
        {
            Attempts += other.Attempts;
            Time += other.Time;
        }
    }
}
