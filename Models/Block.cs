namespace BlockChainP42.Models
{
    public class Block
    {
        public int Index { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string Data { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public List<Transaction> Transactions { get; set; } = new List<Transaction>();
        public string MerkleRoot { get; set; } = string.Empty;
        public int Nonce { get; set; }
        public string Hash { get; set; } = string.Empty;
        public string PrevHash { get; set; } = string.Empty;
    }
}
