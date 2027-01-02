namespace BlockChainP42.Models
{
    public class BlockChainState
    {
        public List<Block> Chain { get; set; } = new List<Block>();
        public List<Transaction> Mempool { get; set; } = new List<Transaction>();
    }
}
