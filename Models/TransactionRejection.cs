namespace BlockChainP42.Models
{
    public class TransactionRejection
    {
        public string TransactionId { get; }
        public string Reason { get; }

        public TransactionRejection(string transactionId, string reason)
        {
            TransactionId = transactionId;
            Reason = reason;
        }
    }
}
