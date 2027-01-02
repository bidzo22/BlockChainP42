namespace BlockChainP42.Models
{
    public class MiningReport
    {
        public Block Block { get; set; } = new Block();
        public List<Transaction> Accepted { get; set; } = new List<Transaction>();
        public List<TransactionRejection> Rejected { get; set; } = new List<TransactionRejection>();
        public decimal MiningReward { get; set; }
        public int MempoolCount { get; set; }

        public decimal TotalFees => Accepted.Sum(transaction => transaction.Fee);
        public decimal MinerReceived => MiningReward + TotalFees;
    }
}
