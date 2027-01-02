using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class DisplayService
    {
        public void ShowChain(List<Block> chain)
        {
            foreach (var block in chain)
            {
                Console.WriteLine($"Index {block.Index}");
                Console.WriteLine($"Data {block.Data}");
                Console.WriteLine($"Author {block.Author}");
                foreach (var transaction in block.Transactions)
                    ShowTransaction(transaction);
                Console.WriteLine($"Timestamp {block.Timestamp.ToString("o")}");
                Console.WriteLine($"Nonce {block.Nonce}");
                Console.WriteLine($"Hash {block.Hash}");
                Console.WriteLine($"PrevHash {block.PrevHash}");
                Console.WriteLine("------------------------------------------------------");
            }
        }

        public void ShowTransaction(Transaction transaction)
        {
            Console.WriteLine($"  From: {transaction.From} | To: {transaction.To} | Amount: {transaction.Amount} | Type: {transaction.Type}");
        }

        public void ShowTransactionsByType(BlockChainService blockChain)
        {
            foreach (var type in Enum.GetValues<TransactionType>())
            {
                if (type == TransactionType.Coinbase)
                    continue;

                var transactions = blockChain.GetTransactionsByType(type);

                Console.WriteLine($"=== {type} ({transactions.Count}) ===");
                if (transactions.Count == 0)
                    Console.WriteLine("  Немає транзакцій");

                foreach (var transaction in transactions)
                    ShowTransaction(transaction);

                Console.WriteLine();
            }
        }

        public void ShowStatus(BlockChainService blockChain)
        {
            bool isValid = blockChain.IsValid();

            Console.ForegroundColor = isValid ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"Blockchain: {(isValid ? "VALID" : "INVALID")}");
            Console.ResetColor();

            for (int i = 0; i < blockChain.Chain.Count; i++)
            {
                string? error = blockChain.GetBlockError(i);
                Console.WriteLine($"  Блок {i}: {(error == null ? "OK" : "ПОШКОДЖЕНО - " + error)}");
            }
        }

        public void ShowBalances(BlockChainService blockChain)
        {
            Console.WriteLine("Баланси:");
            foreach (var wallet in blockChain.GetBalances())
                Console.WriteLine($"  {wallet.Key}: {wallet.Value}");
        }

        public void ShowEconomyAudit(BlockChainService blockChain)
        {
            bool isValid = blockChain.ValidateEconomy(out string message);

            Console.ForegroundColor = isValid ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine(message);
            Console.ResetColor();
        }

        public void ShowMempool(BlockChainService blockChain)
        {
            Console.WriteLine($"Mempool ({blockChain.Mempool.Count}):");
            if (blockChain.Mempool.Count == 0)
                Console.WriteLine("  Порожньо");

            foreach (var transaction in blockChain.Mempool)
            {
                Console.WriteLine($"  Id: {transaction.Id}");
                ShowTransaction(transaction);
            }
        }

        public void ShowWalletBalance(BlockChainService blockChain, string address)
        {
            Console.WriteLine($"{address}: Balance = {blockChain.GetBalance(address)}, Available Balance = {blockChain.GetAvailableBalance(address)}");
        }

        public void ShowOperationResult(OperationResult result)
        {
            Console.ForegroundColor = result.Success ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"{(result.Success ? "УСПІХ" : "ВІДХИЛЕНО")}: {result.Message}");
            Console.ResetColor();
        }

        public void ShowMiningResult(string title, MiningResult result)
        {
            Console.WriteLine($"{title}: спроб {result.Attempts}, час {result.Time.TotalMilliseconds:F0} мс");
        }
    }
}