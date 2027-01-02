using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class HalvingDemo
    {
        private readonly DisplayService _display = new DisplayService();

        public void Run()
        {
            var blockChain = CreateChain();

            Console.WriteLine("=== КРОК 1. Розклад нагород ===");
            for (int first = 1; first <= 25; first += 4)
                Console.WriteLine($"Block {first}-{first + 3} = {blockChain.GetMiningReward(first)}");

            Console.WriteLine();
            Console.WriteLine("=== КРОК 2. Правильний ланцюг ===");
            ShowState(blockChain);

            Console.WriteLine();
            Console.WriteLine("=== КРОК 3. Майнер змінює Coinbase у блоці 9 ===");
            var coinbase = blockChain.Chain[9].Transactions[0];
            Console.WriteLine($"Було:  {coinbase.Amount}");
            coinbase.Amount = 30;
            Console.WriteLine($"Стало: {coinbase.Amount}");
            blockChain.RepairChain();
            Console.WriteLine("Ланцюг перемайнено, щоб приховати підробку");
            Console.WriteLine();
            ShowState(blockChain);
        }

        private BlockChainService CreateChain()
        {
            var blockChain = new BlockChainService();

            for (int i = 1; i <= 14; i++)
            {
                if (i == 5)
                    AddTransfer(blockChain, "Alice", "Charlie", 10, 1);

                if (i == 9)
                {
                    AddTransfer(blockChain, "Alice", "Bob", 20, 2);
                    AddTransfer(blockChain, "Bob", "Charlie", 15, 3);
                }

                blockChain.CreateBlockFromTransactions(i % 2 == 1 ? "Alice" : "Bob");
            }

            return blockChain;
        }

        private void AddTransfer(BlockChainService blockChain, string from, string to, decimal amount, decimal fee)
        {
            blockChain.AddTransaction(new Transaction
            {
                From = from,
                To = to,
                Amount = amount,
                Fee = fee,
                Type = TransactionType.Transfer
            });
        }

        private void ShowState(BlockChainService blockChain)
        {
            Console.WriteLine($"Перевірка хешів IsValid(): {blockChain.IsValid()}");
            _display.ShowMiningRewards(blockChain);
            _display.ShowBalances(blockChain);
        }
    }
}
