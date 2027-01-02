using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class SignatureService
    {
        public void Sign(Transaction transaction, Wallet wallet)
        {
            transaction.Signature = wallet.Sign(GetData(transaction));
        }

        public bool Verify(Transaction transaction, string publicKey)
        {
            if (string.IsNullOrEmpty(transaction.Signature))
                return false;

            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKey), out _);

            return key.VerifyData(
                GetData(transaction),
                Convert.FromBase64String(transaction.Signature),
                HashAlgorithmName.SHA256);
        }

        private byte[] GetData(Transaction transaction)
        {
            string json = JsonSerializer.Serialize(new
            {
                transaction.From,
                transaction.To,
                transaction.Amount,
                        transaction.Fee,
                transaction.Type
            });

            return Encoding.UTF8.GetBytes(json);
        }
    }
}