namespace BlockChainP42.Models
{
    public class RewardCheck
    {
        public int BlockIndex { get; set; }
        public decimal ExpectedReward { get; set; }
        public decimal Fees { get; set; }
        public decimal ActualCoinbase { get; set; }

        public decimal ExpectedCoinbase => ExpectedReward + Fees;
        public bool IsValid => ActualCoinbase == ExpectedCoinbase;
    }
}
