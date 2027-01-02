using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class EconomyDemo
    {
        private readonly DisplayService _display = new DisplayService();

        public void Run()
        {
            Console.WriteLine("=== ПРАВИЛЬНИЙ ЛАНЦЮГ ===");
            var blockChain = CreateChain();
            foreach (var block in blockChain.Chain)
            {
                Console.WriteLine($"Block #{block.Index}");
                foreach (var transaction in block.Transactions)
                    _display.ShowTransaction(transaction);
            }
            _display.ShowBalances(blockChain);
            _display.ShowEconomyAudit(blockChain);

            RunAttack("1. Сума змінена, хеші не перераховано", false,
                chain => chain[4].Transactions[1].Amount = 25);

            RunAttack("2. Alice витрачає більше, ніж має", true,
                chain => chain[4].Transactions[1].Amount = 25);

            RunAttack("3. Майнер записав собі нагороду 100", true,
                chain => chain[6].Transactions[0].Amount = 100);

            RunAttack("4. Дві coinbase-транзакції в одному блоці", true,
                chain => chain[5].Transactions.Add(new Transaction
                {
                    From = BlockChainService.SystemName,
                    To = "Bob",
                    Amount = BlockChainService.MiningReward,
                    Type = TransactionType.Coinbase
                }));

            RunAttack("5. Bob сам створює собі coinbase", true,
                chain => chain[3].Transactions[0].From = "Bob");
        }

        private BlockChainService CreateChain()
        {
            var blockChain = new BlockChainService();

            blockChain.CreateBlockFromTransactions("Alice");
            blockChain.CreateBlockFromTransactions("Alice");

            AddTransfer(blockChain, "Alice", "Bob", 8);
            blockChain.CreateBlockFromTransactions("Bob");

            AddTransfer(blockChain, "Alice", "Charlie", 5);
            blockChain.CreateBlockFromTransactions("Bob");

            AddTransfer(blockChain, "Bob", "Alice", 6);
            blockChain.CreateBlockFromTransactions("Charlie");

            AddTransfer(blockChain, "Charlie", "Bob", 3);
            blockChain.CreateBlockFromTransactions("Alice");

            return blockChain;
        }

        private void AddTransfer(BlockChainService blockChain, string from, string to, decimal amount)
        {
            blockChain.AddTransaction(new Transaction
            {
                From = from,
                To = to,
                Amount = amount,
                Type = TransactionType.Transfer
            });
        }

        private void RunAttack(string title, bool remine, Action<List<Block>> attack)
        {
            Console.WriteLine();
            Console.WriteLine($"=== ПІДРОБКА {title} ===");

            var blockChain = CreateChain();
            attack(blockChain.Chain);

            if (remine)
                blockChain.RepairChain();

            Console.WriteLine($"Ланцюг перемайнено: {(remine ? "так" : "ні")}");
            Console.WriteLine($"Перевірка хешів IsValid(): {blockChain.IsValid()}");
            _display.ShowEconomyAudit(blockChain);
        }
    }
}