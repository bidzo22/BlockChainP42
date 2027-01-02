using System.Diagnostics;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class BlockChainService
    {
        public const string SystemName = "SYSTEM";
        public const decimal MiningReward = 10;

        private const int Difficulty = 4;
        private static readonly string Target = new string('0', Difficulty);

        public List<Block> Chain { get; set; }
        public List<Transaction> Mempool { get; set; }

        private readonly HashingService _hashingService;

        public BlockChainService()
        {
            _hashingService = new HashingService();
            Chain = new List<Block>();
            Mempool = new List<Transaction>();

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
            Mempool.Add(transaction);
        }

        public OperationResult CancelTransaction(string transactionId, string senderAddress)
        {
            var transaction = Mempool.FirstOrDefault(item => item.Id == transactionId);

            if (transaction == null)
                return new OperationResult(false, $"транзакції {transactionId} немає у Mempool");

            if (transaction.From != senderAddress)
                return new OperationResult(false, $"{senderAddress} не є відправником транзакції {transactionId}");

            Mempool.Remove(transaction);
            return new OperationResult(true, $"транзакцію {transactionId} скасовано");
        }

        public decimal GetAvailableBalance(string address)
        {
            decimal reserved = Mempool
                .Where(transaction => transaction.From == address)
                .Sum(transaction => transaction.Amount);

            return GetBalance(address) - reserved;
        }

        public decimal GetBalance(string address)
        {
            return GetBalances().GetValueOrDefault(address);
        }

        public Block CreateBlockFromTransactions(string miner)
        {
            var transactions = new List<Transaction>
            {
                new Transaction
                {
                    From = SystemName,
                    To = miner,
                    Amount = MiningReward,
                    Type = TransactionType.Coinbase
                }
            };
            transactions.AddRange(Mempool);

            Block lastBlock = Chain[^1];

            var newBlock = new Block()
            {
                Index = lastBlock.Index + 1,
                Data = $"Transactions: {transactions.Count}",
                Author = miner,
                Transactions = transactions,
                PrevHash = lastBlock.Hash,
            };

            Mine(newBlock);
            Chain.Add(newBlock);
            Mempool = new List<Transaction>();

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

        public bool ValidateEconomy(out string message)
        {
            var balances = new Dictionary<string, decimal>();

            for (int i = 0; i < Chain.Count; i++)
            {
                string? error = GetBlockError(i)
                    ?? GetCoinbaseError(Chain[i])
                    ?? ApplyTransactions(Chain[i], balances);

                if (error != null)
                {
                    message = $"Block #{Chain[i].Index} INVALID\nПричина: {error}.";
                    return false;
                }
            }

            message = "Blockchain economy is valid.";
            return true;
        }

        public Dictionary<string, decimal> GetBalances()
        {
            var balances = new Dictionary<string, decimal>();

            foreach (var transaction in Chain.SelectMany(block => block.Transactions))
                MoveCoins(transaction, balances);

            return balances;
        }

        private string? GetCoinbaseError(Block block)
        {
            var coinbases = block.Transactions
                .Where(transaction => transaction.Type == TransactionType.Coinbase)
                .ToList();

            foreach (var coinbase in coinbases)
            {
                if (coinbase.From != SystemName)
                    return $"{coinbase.From} намагається створити coinbase-транзакцію, дозволено лише {SystemName}";
            }

            if (coinbases.Count > 1)
                return $"у блоці {coinbases.Count} coinbase-транзакції, дозволено не більше однієї";

            if (coinbases.Count == 1 && coinbases[0].Amount != MiningReward)
                return $"неправильна нагорода майнеру. Дозволено {MiningReward}, записано {coinbases[0].Amount}";

            return null;
        }

        private string? ApplyTransactions(Block block, Dictionary<string, decimal> balances)
        {
            foreach (var transaction in block.Transactions)
            {
                if (transaction.Type != TransactionType.Coinbase)
                {
                    if (transaction.From == SystemName)
                        return $"{SystemName} може бути відправником лише в coinbase-транзакції";

                    if (transaction.Amount <= 0)
                        return $"{transaction.From} надсилає неприпустиму суму {transaction.Amount}";

                    decimal balance = balances.GetValueOrDefault(transaction.From);
                    if (balance < transaction.Amount)
                        return $"{transaction.From} намагається витратити {transaction.Amount} монет при балансі {balance}";
                }

                MoveCoins(transaction, balances);

                foreach (var wallet in balances)
                {
                    if (wallet.Value < 0)
                        return $"баланс {wallet.Key} став від'ємним: {wallet.Value}";
                }
            }

            return null;
        }

        private void MoveCoins(Transaction transaction, Dictionary<string, decimal> balances)
        {
            if (transaction.Type != TransactionType.Coinbase)
                balances[transaction.From] = balances.GetValueOrDefault(transaction.From) - transaction.Amount;

            balances[transaction.To] = balances.GetValueOrDefault(transaction.To) + transaction.Amount;
        }
    }
}