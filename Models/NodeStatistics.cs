namespace BlockChainP42.Models
{
    public class NodeStatistics
    {
        public int Blocks { get; set; }
        public int Transactions { get; set; }
        public int MempoolCount { get; set; }
        public decimal PendingFees { get; set; }
        public TimeSpan? AverageMiningTime { get; set; }
        public decimal CurrentMiningReward { get; set; }
        public int? NextHalvingBlock { get; set; }
        public int PeersCount { get; set; }
    }
}
