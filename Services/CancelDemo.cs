using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class CancelDemo
    {
        private readonly DisplayService _display = new DisplayService();

        public void Run()
        {
            var blockChain = new BlockChainService(10, 1000, 10);
            for (int i = 0; i < 5; i++)
                blockChain.CreateBlockFromTransactions("Alice");

            Console.WriteLine("=== КРОК 1. Початковий баланс ===");
            ShowBalance(blockChain);

            var transaction = new Transaction
            {
                From = "Alice",
                To = "Bob",
                Amount = 30,
                Type = TransactionType.Transfer
            };
            blockChain.AddTransaction(transaction);

            Console.WriteLine("=== КРОК 2. Alice створює транзакцію Bob на 30 ===");
            _display.ShowMempool(blockChain);
            ShowBalance(blockChain);

            Console.WriteLine("=== КРОК 3. Bob намагається скасувати транзакцію Alice ===");
            _display.ShowOperationResult(blockChain.CancelTransaction(transaction.Id, "Bob"));
            _display.ShowMempool(blockChain);
            ShowBalance(blockChain);

            Console.WriteLine("=== КРОК 4. Alice скасовує свою транзакцію ===");
            _display.ShowOperationResult(blockChain.CancelTransaction(transaction.Id, "Alice"));
            _display.ShowMempool(blockChain);
            ShowBalance(blockChain);

            Console.WriteLine("=== КРОК 5. Alice скасовує ту саму транзакцію ще раз ===");
            _display.ShowOperationResult(blockChain.CancelTransaction(transaction.Id, "Alice"));
        }

        private void ShowBalance(BlockChainService blockChain)
        {
            _display.ShowWalletBalance(blockChain, "Alice");
            Console.WriteLine();
        }
    }
}
