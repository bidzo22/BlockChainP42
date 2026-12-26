using System.Security.Cryptography;

namespace BlockChainP42.Models
{
    public class Wallet
    {
        private readonly ECDsa _key;

        public string Name { get; }
        public string PublicKey { get; }
        public string Address { get; }

        public Wallet(string name)
        {
            _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

            byte[] publicKeyBytes = _key.ExportSubjectPublicKeyInfo();

            Name = name;
            PublicKey = Convert.ToBase64String(publicKeyBytes);
            Address = Convert.ToHexString(SHA256.HashData(publicKeyBytes)).ToLower()[..40];
        }

        public string Sign(byte[] data)
        {
            return Convert.ToBase64String(_key.SignData(data, HashAlgorithmName.SHA256));
        }
    }
}