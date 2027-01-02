using System.Diagnostics;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class BlockChainService
    {
        public const string SystemName = "SYSTEM";

        private const int Difficulty = 4;
        private static readonly string Target = new string('0', Difficulty);

        public List<Block> Chain { get; set; }
        public List<Transaction> Mempool { get; set; }

        private readonly HashingService _hashingService;
        private readonly MerkleService _merkleService = new MerkleService();
        private readonly decimal _initialReward;
        private readonly int _halvingInterval;
        private readonly decimal _minimumReward;

        public BlockChainService(decimal initialReward = 64, int halvingInterval = 4, decimal minimumReward = 2)
        {
            _initialReward = initialReward;
            _halvingInterval = halvingInterval;
            _minimumReward = minimumReward;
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
            AddMinedBlock(data, author, new List<Transaction>());
        }

        private Block AddMinedBlock(string data, string miner, List<Transaction> transactions)
        {
            Block lastBlock = Chain[^1];
            int index = lastBlock.Index + 1;

            var coinbase = new Transaction
            {
                From = SystemName,
                To = miner,
                Amount = GetMiningReward(index) + transactions.Sum(transaction => transaction.Fee),
                Type = TransactionType.Coinbase
            };

            var newBlock = new Block()
            {
                Index = index,
                Data = data,
                Author = miner,
                Transactions = new List<Transaction> { coinbase },
                PrevHash = lastBlock.Hash,
            };
            newBlock.Transactions.AddRange(transactions);

            Mine(newBlock);
            Chain.Add(newBlock);

            return newBlock;
        }

        public decimal GetMiningReward(int blockIndex)
        {
            if (blockIndex < 1)
                return 0;

            int halvings = (blockIndex - 1) / _halvingInterval;
            decimal reward = _initialReward;

            for (int i = 0; i < halvings && reward > _minimumReward; i++)
                reward /= 2;

            return Math.Max(reward, _minimumReward);
        }

        public List<RewardCheck> ValidateMiningRewards()
        {
            return Chain
                .Where(block => block.Index > 0)
                .Select(block => new RewardCheck
                {
                    BlockIndex = block.Index,
                    ExpectedReward = GetMiningReward(block.Index),
                    Fees = GetFees(block),
                    ActualCoinbase = GetCoinbaseAmount(block)
                })
                .ToList();
        }

        public decimal GetTotalCoinsCreated()
        {
            return Chain
                .Where(block => block.Transactions.Any(transaction => transaction.Type == TransactionType.Coinbase))
                .Sum(block => GetCoinbaseAmount(block) - GetFees(block));
        }

        private decimal GetFees(Block block)
        {
            return block.Transactions
                .Where(transaction => transaction.Type != TransactionType.Coinbase)
                .Sum(transaction => transaction.Fee);
        }

        private decimal GetCoinbaseAmount(Block block)
        {
            return block.Transactions
                .Where(transaction => transaction.Type == TransactionType.Coinbase)
                .Sum(transaction => transaction.Amount);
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
                .Sum(transaction => transaction.Amount + transaction.Fee);

            return GetBalance(address) - reserved;
        }

        public decimal GetBalance(string address)
        {
            return GetBalances().GetValueOrDefault(address);
        }

        public Block CreateBlockFromTransactions(string miner)
        {
            var newBlock = AddMinedBlock($"Transactions: {Mempool.Count + 1}", miner, Mempool);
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
            block.MerkleRoot = _merkleService.ComputeRoot(block.Transactions);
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

            if (block.MerkleRoot != _merkleService.ComputeRoot(block.Transactions))
                return "транзакції змінено, MerkleRoot не збігається";

            if (block.Hash != _hashingService.ComputeHash(block))
                return "дані змінено, хеш не збігається";

            if (!block.Hash.StartsWith(Target, StringComparison.Ordinal))
                return "Proof of Work не виконано, блок не змайнено";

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

            decimal allowed = GetMiningReward(block.Index) + GetFees(block);
            if (coinbases.Count == 1 && coinbases[0].Amount != allowed)
                return $"неправильна нагорода майнеру. Дозволено {allowed}, записано {coinbases[0].Amount}";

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

                    if (transaction.Fee < 0)
                        return $"{transaction.From} вказує від'ємну комісію {transaction.Fee}";

                    decimal spent = transaction.Amount + transaction.Fee;
                    decimal balance = balances.GetValueOrDefault(transaction.From);
                    if (balance < spent)
                        return $"{transaction.From} намагається витратити {spent} монет при балансі {balance}";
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
                balances[transaction.From] = balances.GetValueOrDefault(transaction.From) - transaction.Amount - transaction.Fee;

            balances[transaction.To] = balances.GetValueOrDefault(transaction.To) + transaction.Amount;
        }
    }
}
