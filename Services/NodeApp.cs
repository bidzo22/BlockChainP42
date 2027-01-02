using System.Globalization;
using System.Net.Sockets;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class NodeApp
    {
        private readonly WalletStore _wallets = new WalletStore();
        private readonly SignatureService _signatureService = new SignatureService();
        private readonly NodeDisplay _display;

        public NodeApp()
        {
            _display = new NodeDisplay(_wallets.GetName);
        }

        public void Run()
        {
            int port = ReadPort();
            var node = new Node(port, ReadPeers(port));
            node.Log += message => Console.WriteLine($"[Нода {port}] {message}");

            try
            {
                node.Start();
            }
            catch (SocketException)
            {
                Console.WriteLine($"Порт {port} уже зайнятий, виберіть інший.");
                return;
            }

            Console.WriteLine($"Ноду {port} запущено.");
            if (File.Exists(node.StatePath))
                Console.WriteLine("Знайдено збережений стан. Щоб завантажити його, виберіть 6.");

            node.Synchronize();
            RunMenu(node);
            node.Stop();
            Console.WriteLine($"Ноду {port} зупинено.");
        }

        private void RunMenu(Node node)
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine($"=== НОДА {node.Port} ===");
                Console.WriteLine("1 - Створити транзакцію");
                Console.WriteLine("2 - Показати Mempool");
                Console.WriteLine("3 - Змайнити блок");
                Console.WriteLine("4 - Показати ланцюг і баланси");
                Console.WriteLine("5 - Зберегти стан");
                Console.WriteLine("6 - Завантажити стан");
                Console.WriteLine("7 - Синхронізувати Chain із сусідами");
                Console.WriteLine("8 - Статистика ноди");
                Console.WriteLine("0 - Зупинити ноду");

                string choice = ReadText("Вибір: ");
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        _display.ShowResult(node.CreateTransaction(ReadTransaction()));
                        break;

                    case "2":
                        node.Read(_display.ShowMempool);
                        break;

                    case "3":
                        _display.ShowMiningReport(node.MineBlock(ReadWallet("Ім'я майнера: ").Address));
                        break;

                    case "4":
                        node.Read(_display.ShowChain);
                        break;

                    case "5":
                        _display.ShowResult(node.Save());
                        Console.WriteLine($"Файл: {node.StatePath}");
                        break;

                    case "6":
                        _display.ShowResult(node.Load(out var removed));
                        _display.ShowRejected("Видалено з Mempool:", removed);
                        node.Read(blockChain => Console.WriteLine($"Blocks: {blockChain.Chain.Count}, Mempool: {blockChain.Mempool.Count}, IsValid: {blockChain.IsValid()}"));
                        break;

                    case "7":
                        node.Synchronize();
                        break;

                    case "8":
                        _display.ShowStatistics(node.GetStatistics());
                        break;

                    case "0":
                        return;

                    default:
                        Console.WriteLine("Немає такого пункту.");
                        break;
                }
            }
        }

        private Transaction ReadTransaction()
        {
            var sender = ReadWallet("From: ");
            var transaction = new Transaction
            {
                From = sender.Address,
                To = ReadWallet("To: ").Address,
                Amount = ReadNumber("Amount: ", 0.01m, 1000000),
                Fee = ReadNumber("Fee: ", 0, 1000000),
                Type = ReadType(),
                CreatedAt = DateTime.UtcNow
            };
            _signatureService.Sign(transaction, sender);
            return transaction;
        }

        private Wallet ReadWallet(string title)
        {
            return _wallets.GetOrCreate(ReadText(title));
        }

        private TransactionType ReadType()
        {
            while (true)
            {
                string input = ReadText("Type (1 - Transfer, 2 - Purchase, 3 - Gift): ");
                if (int.TryParse(input, out int number) && number >= 1 && number <= 3)
                    return (TransactionType)number;
                Console.WriteLine("Немає такого типу.");
            }
        }

        private int ReadPort()
        {
            while (true)
            {
                string input = ReadText("Порт цієї ноди (наприклад 5001): ");
                if (int.TryParse(input, out int port) && port >= 1024 && port <= 65535)
                    return port;
                Console.WriteLine("Введіть один порт від 1024 до 65535.");
            }
        }

        private List<int> ReadPeers(int port)
        {
            while (true)
            {
                string input = ReadText("Порти сусідніх нод через кому (0 - немає): ");
                if (input == "0")
                    return new List<int>();

                var parts = input.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                var peers = new List<int>();
                foreach (string part in parts)
                {
                    if (int.TryParse(part, out int peer) && peer >= 1024 && peer <= 65535 && peer != port)
                        peers.Add(peer);
                }

                if (peers.Count > 0 && peers.Count == parts.Length)
                    return peers.Distinct().ToList();

                Console.WriteLine("Введіть порти інших нод, наприклад 5002,5003.");
            }
        }

        private string ReadText(string title)
        {
            while (true)
            {
                Console.Write(title);
                string? input = Console.ReadLine();
                if (input == null)
                    Environment.Exit(0);
                if (!string.IsNullOrWhiteSpace(input))
                    return input.Trim();
                Console.WriteLine("Поле не може бути порожнім.");
            }
        }

        private decimal ReadNumber(string title, decimal min, decimal max)
        {
            while (true)
            {
                string input = ReadText(title).Replace(',', '.');
                if (decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal number) && number >= min && number <= max)
                    return number;
                Console.WriteLine($"Введіть число від {min} до {max}.");
            }
        }
    }
}
