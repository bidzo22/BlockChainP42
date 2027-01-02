using System.Globalization;
using System.Net.Sockets;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class NodeApp
    {
        private readonly DisplayService _display = new DisplayService();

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
                Console.WriteLine("0 - Зупинити ноду");

                string choice = ReadText("Вибір: ");
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        _display.ShowOperationResult(node.CreateTransaction(ReadTransaction()));
                        break;

                    case "2":
                        node.Read(_display.ShowMempool);
                        break;

                    case "3":
                        var block = node.MineBlock(ReadText("Ім'я майнера: "));
                        Console.WriteLine($"Створено блок {block.Index}, транзакцій: {block.Transactions.Count}");
                        Console.WriteLine($"Hash {block.Hash}");
                        break;

                    case "4":
                        node.Read(ShowChain);
                        break;

                    case "5":
                        _display.ShowOperationResult(node.Save());
                        Console.WriteLine($"Файл: {node.StatePath}");
                        break;

                    case "6":
                        _display.ShowOperationResult(node.Load());
                        node.Read(_display.ShowStatus);
                        break;

                    case "0":
                        return;

                    default:
                        Console.WriteLine("Немає такого пункту.");
                        break;
                }
            }
        }

        private void ShowChain(BlockChainService blockChain)
        {
            _display.ShowChain(blockChain.Chain);
            _display.ShowStatus(blockChain);
            _display.ShowBalances(blockChain);
            _display.ShowEconomyAudit(blockChain);
        }

        private Transaction ReadTransaction()
        {
            return new Transaction
            {
                From = ReadText("From: "),
                To = ReadText("To: "),
                Amount = ReadNumber("Amount: ", 0.01m, 1000000),
                Fee = ReadNumber("Fee: ", 0, 1000000),
                Type = (TransactionType)(int)ReadNumber("Type (1 - Transfer, 2 - Purchase, 3 - Gift): ", 1, 3)
            };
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