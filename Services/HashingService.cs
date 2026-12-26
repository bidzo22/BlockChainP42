using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class HashingService
    {
        public string ComputeHash(Block block)
        {
            string transactions = JsonSerializer.Serialize(block.Transactions);
            string rawData = $"{block.Index}{block.Data}{block.Timestamp.ToString("o")}{block.Author}|{transactions}|{block.Nonce}|{block.PrevHash}";
            return ComputeSha256(rawData);
        }

        private string ComputeSha256(string input)
        {
            var inputBytes = Encoding.UTF8.GetBytes(input);
            var hashBytes = SHA256.HashData(inputBytes);

            return Convert.ToHexString(hashBytes).ToLower();
        }
    }
}