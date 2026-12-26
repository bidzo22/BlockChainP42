using System.Diagnostics;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class BlockChainService
    {
        private const int Difficulty = 4;
        private static readonly string Target = new string('0', Difficulty);

        public List<Block> Chain { get; set; }
        public List<Transaction> PendingTransactions { get; set; }

        private readonly HashingService _hashingService;

        public BlockChainService()
        {
            _hashingService = new HashingService();
            Chain = new List<Block>();
            PendingTransactions = new List<Transaction>();

            AddGenesisBlock();
        }

        private void AddGenesisBlock()
        {
            var genesis = new Block()
            {
                Index = 0,
                Data = "0",
                Author = "System",
                Timestamp = new DateTime(1900, 1, 1),
                PrevHash = "0"
            };
            Mine(genesis);
            Chain.Add(genesis);
        }

        public void AddBlock(string data, string author)
        {
            Block lastBlock = Chain[^1];

            var newBlock = new Block()
            {
                Index = lastBlock.Index + 1,
                Data = data,
                Author = author,
                PrevHash = lastBlock.Hash,
            };

            Mine(newBlock);
            Chain.Add(newBlock);
        }

        public void AddTransaction(Transaction transaction)
        {
            PendingTransactions.Add(transaction);
        }

        public Block CreateBlockFromTransactions(string author)
        {
            Block lastBlock = Chain[^1];

            var newBlock = new Block()
            {
                Index = lastBlock.Index + 1,
                Data = $"Transactions: {PendingTransactions.Count}",
                Author = author,
                Transactions = PendingTransactions,
                PrevHash = lastBlock.Hash,
            };

            Mine(newBlock);
            Chain.Add(newBlock);
            PendingTransactions = new List<Transaction>();

            return newBlock;
        }

        public List<Transaction> GetTransactionsByType(TransactionType type)
        {
            return Chain
                .SelectMany(block => block.Transactions)
                .Where(transaction => transaction.Type == type)
                .ToList();
        }

        public void ChangeData(int index, string newData)
        {
            Chain[index].Data = newData;
        }

        public void RecalculateHash(int index)
        {
            Chain[index].Hash = _hashingService.ComputeHash(Chain[index]);
        }

        private MiningResult Mine(Block block)
        {
            var stopwatch = Stopwatch.StartNew();
            long attempts = 0;
            block.Nonce = -1;

            do
            {
                block.Nonce++;
                attempts++;
                block.Hash = _hashingService.ComputeHash(block);
            }
            while (!block.Hash.StartsWith(Target, StringComparison.Ordinal));

            stopwatch.Stop();
            return new MiningResult { Attempts = attempts, Time = stopwatch.Elapsed };
        }

        public MiningResult RemineBlock(int index)
        {
            var block = Chain[index];
            block.PrevHash = index == 0 ? "0" : Chain[index - 1].Hash;
            return Mine(block);
        }

        public MiningResult RepairChain()
        {
            var total = new MiningResult();
            int start = FindFirstInvalidIndex();
            if (start == -1)
                return total;

            for (int i = start; i < Chain.Count; i++)
                total.Add(RemineBlock(i));

            return total;
        }

        public int FindFirstInvalidIndex()
        {
            for (int i = 0; i < Chain.Count; i++)
            {
                if (GetBlockError(i) != null)
                    return i;
            }
            return -1;
        }

        public string? GetBlockError(int index)
        {
            var block = Chain[index];

            if (block.Hash != _hashingService.ComputeHash(block))
                return "дані змінено, хеш не збігається";

            if (!block.Hash.StartsWith(Target, StringComparison.Ordinal))
                return "блок не змайнено";

            string expectedPrevHash = index == 0 ? "0" : Chain[index - 1].Hash;
            if (block.PrevHash != expectedPrevHash)
                return "PrevHash не збігається з хешем попереднього блоку";

            return null;
        }

        public bool IsValid()
        {
            return FindFirstInvalidIndex() == -1;
        }
    }
}