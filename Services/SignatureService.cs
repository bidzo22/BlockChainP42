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
            transaction.PublicKey = wallet.PublicKey;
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

        public bool VerifySender(Transaction transaction)
        {
            if (string.IsNullOrEmpty(transaction.PublicKey))
                return false;

            try
            {
                return Wallet.GetAddress(transaction.PublicKey) == transaction.From
                    && Verify(transaction, transaction.PublicKey);
            }
            catch (Exception exception) when (exception is FormatException or CryptographicException)
            {
                return false;
            }
        }

        private byte[] GetData(Transaction transaction)
        {
            string json = JsonSerializer.Serialize(new
            {
                transaction.Id,
                transaction.From,
                transaction.To,
                transaction.Amount,
                transaction.Fee,
                transaction.Type,
                transaction.CreatedAt
            });

            return Encoding.UTF8.GetBytes(json);
        }
    }
}
