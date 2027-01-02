namespace BlockChainP42.Models
{
    public class NetworkMessage
    {
        public int SenderPort { get; set; }
        public Transaction Transaction { get; set; } = new Transaction();
    }
}