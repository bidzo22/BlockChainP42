using System.Text.Json.Serialization;

namespace BlockChainP42.Models
{
    public class Transaction
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
        public string From { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal Fee { get; set; }
        public TransactionType Type { get; set; }
        public string Signature { get; set; } = string.Empty;

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? PublicKey { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public DateTime? CreatedAt { get; set; }
    }
}
