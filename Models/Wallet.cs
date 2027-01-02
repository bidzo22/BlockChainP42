using System.Security.Cryptography;

namespace BlockChainP42.Models
{
    public class Wallet
    {
        private readonly ECDsa _key;

        public string Name { get; }
        public string PublicKey { get; }
        public string Address { get; }

        public Wallet(string name) : this(name, ECDsa.Create(ECCurve.NamedCurves.nistP256))
        {
        }

        private Wallet(string name, ECDsa key)
        {
            _key = key;
            Name = name;
            PublicKey = Convert.ToBase64String(key.ExportSubjectPublicKeyInfo());
            Address = GetAddress(PublicKey);
        }

        public static Wallet Import(string name, string privateKey)
        {
            var key = ECDsa.Create();
            key.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKey), out _);
            return new Wallet(name, key);
        }

        public static string GetAddress(string publicKey)
        {
            byte[] hash = SHA256.HashData(Convert.FromBase64String(publicKey));
            return Convert.ToHexString(hash).ToLower()[..40];
        }

        public string ExportPrivateKey()
        {
            return Convert.ToBase64String(_key.ExportPkcs8PrivateKey());
        }

        public string Sign(byte[] data)
        {
            return Convert.ToBase64String(_key.SignData(data, HashAlgorithmName.SHA256));
        }
    }
}
