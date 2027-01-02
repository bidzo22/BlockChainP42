namespace BlockChainP42.Models
{
    public enum NetworkMessageType
    {
        Transaction = 1,
        Chain = 2,
        GetChain = 3
    }

    public class NetworkMessage
    {
        public NetworkMessageType Type { get; set; }
        public int SenderPort { get; set; }
        public Transaction? Transaction { get; set; }
        public List<Block>? Chain { get; set; }
    }
}
