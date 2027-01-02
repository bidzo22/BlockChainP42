using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class MerkleDemo
    {
        private readonly MerkleService _merkleService = new MerkleService();
        private readonly DisplayService _display = new DisplayService();

        public void Run()
        {
            var block = CreateBlock();

            Console.WriteLine($"=== КРОК 1. Блок {block.Index} ===");
            foreach (var item in block.Transactions)
            {
                Console.WriteLine($"  Id: {item.Id}");
                _display.ShowTransaction(item);
            }
            Console.WriteLine($"MerkleRoot: {block.MerkleRoot}");
            Console.WriteLine();

            var transaction = block.Transactions[4];
            Console.WriteLine("=== КРОК 2. Вибрана транзакція ===");
            Console.WriteLine($"  Id: {transaction.Id}");
            _display.ShowTransaction(transaction);
            Console.WriteLine();

            var proof = _merkleService.GenerateMerkleProof(block, transaction.Id)!;
            Console.WriteLine("=== КРОК 3. Merkle Proof ===");
            for (int i = 0; i < proof.Count; i++)
                Console.WriteLine($"  {i + 1}: {proof[i]}");
            Console.WriteLine();

            Console.WriteLine("=== КРОК 4. Справжня транзакція ===");
            ShowResult(block, transaction, proof);

            decimal originalAmount = transaction.Amount;
            transaction.Amount = 1000;
            Console.WriteLine($"=== КРОК 5. Amount змінено: {originalAmount} -> {transaction.Amount} ===");
            ShowResult(block, transaction, proof);
            transaction.Amount = originalAmount;

            var foreign = CreateTransaction("Hacker", 500);
            Console.WriteLine("=== КРОК 6. Транзакції немає в блоці ===");
            bool isFound = _merkleService.GenerateMerkleProof(block, foreign.Id) != null;
            Console.WriteLine($"Proof для неї побудовано: {(isFound ? "так" : "ні, транзакцію не знайдено")}");
            Console.WriteLine("Перевірка з чужим Proof:");
            ShowResult(block, foreign, proof);
        }

        private Block CreateBlock()
        {
            var blockChain = new BlockChainService();
            blockChain.CreateBlockFromTransactions("Alice");
            blockChain.CreateBlockFromTransactions("Alice");

            string[] receivers = { "Bob", "Charlie", "Oleg", "Alex", "Maria", "Ivan", "Anna" };
            for (int i = 0; i < receivers.Length; i++)
                blockChain.AddTransaction(CreateTransaction(receivers[i], i + 1));

            return blockChain.CreateBlockFromTransactions("Bob");
        }

        private Transaction CreateTransaction(string to, decimal amount)
        {
            return new Transaction
            {
                From = "Alice",
                To = to,
                Amount = amount,
                Type = TransactionType.Transfer
            };
        }

        private void ShowResult(Block block, Transaction transaction, List<string> proof)
        {
            bool isValid = _merkleService.VerifyMerkleProof(transaction, proof, block.MerkleRoot);

            Console.WriteLine($"Transaction Id: {transaction.Id}");
            Console.WriteLine($"Transactions in Block: {block.Transactions.Count}");
            Console.WriteLine($"Hashes in Proof: {proof.Count}");
            Console.ForegroundColor = isValid ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"Proof Valid: {isValid}");
            Console.ResetColor();
            Console.WriteLine();
        }
    }
}
