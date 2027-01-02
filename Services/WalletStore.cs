using System.Text.Json;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class WalletStore
    {
        private readonly string _path = Path.Combine(AppContext.BaseDirectory, "wallets.json");

        public Wallet GetOrCreate(string name)
        {
            var keys = ReadKeys();
            if (keys.TryGetValue(name, out string? privateKey))
                return Wallet.Import(name, privateKey);

            var wallet = new Wallet(name);
            keys[name] = wallet.ExportPrivateKey();
            File.WriteAllText(_path, JsonSerializer.Serialize(keys));
            return wallet;
        }

        public string GetName(string address)
        {
            foreach (var (name, privateKey) in ReadKeys())
            {
                if (Wallet.Import(name, privateKey).Address == address)
                    return name;
            }
            return address;
        }

        private Dictionary<string, string> ReadKeys()
        {
            if (!File.Exists(_path))
                return new Dictionary<string, string>();

            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(_path))
                ?? new Dictionary<string, string>();
        }
    }
}
