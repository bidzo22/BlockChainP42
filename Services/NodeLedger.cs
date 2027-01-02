using System.Diagnostics;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class NodeLedger
    {
        public const int MaxMempoolTransactions = 20;
        public const int MaxBlockTransactions = 5;
        public static readonly TimeSpan MaxWaitingTime = TimeSpan.FromMinutes(5);

        private readonly SignatureService _signatureService = new SignatureService();
        private readonly ChainValidator _chainValidator = new ChainValidator();
        private readonly List<TimeSpan> _miningTimes = new List<TimeSpan>();
        private readonly Func<DateTime> _clock;

        public BlockChainService BlockChain { get; } = new BlockChainService();

        public NodeLedger(Func<DateTime>? clock = null)
        {
            _clock = clock ?? (() => DateTime.UtcNow);
        }

        public OperationResult AddTransaction(Transaction transaction)
        {
            string? reason = GetAddError(transaction);
            if (reason != null)
                return new OperationResult(false, reason);

            BlockChain.AddTransaction(transaction);
            return new OperationResult(true, $"транзакцію {transaction.Id} додано в Mempool");
        }

        public MiningReport MineBlock(string minerAddress)
        {
            var report = new MiningReport();
            var remaining = new List<Transaction>();
            var confirmedIds = GetConfirmedIds();
            var balances = BlockChain.GetBalances();

            var candidates = BlockChain.Mempool
                .OrderByDescending(transaction => transaction.Fee)
                .ThenBy(transaction => transaction.CreatedAt);

            foreach (var transaction in candidates)
            {
                if (report.Accepted.Count == MaxBlockTransactions && !IsExpired(transaction))
                {
                    remaining.Add(transaction);
                    continue;
                }

                string? reason = GetPendingError(transaction, confirmedIds, balances);
                if (reason != null)
                {
                    report.Rejected.Add(new TransactionRejection(transaction.Id, reason));
                    continue;
                }

                balances[transaction.From] -= transaction.Amount + transaction.Fee;
                report.Accepted.Add(transaction);
            }

            BlockChain.Mempool = report.Accepted;
            var stopwatch = Stopwatch.StartNew();
            report.Block = BlockChain.CreateBlockFromTransactions(minerAddress);
            _miningTimes.Add(stopwatch.Elapsed);
            BlockChain.Mempool = remaining;

            report.MiningReward = BlockChain.GetMiningReward(report.Block.Index);
            report.MempoolCount = remaining.Count;
            return report;
        }

        public OperationResult ReplaceChain(List<Block> chain, out List<TransactionRejection> removed)
        {
            removed = new List<TransactionRejection>();

            string? error = _chainValidator.GetError(chain);
            if (error != null)
                return new OperationResult(false, error);

            int currentCount = BlockChain.Chain.Count;
            if (chain.Count <= currentCount)
                return new OperationResult(false, $"Chain не довший за поточний ({chain.Count} проти {currentCount})");

            BlockChain.Chain = chain;
            removed = RevalidateMempool();
            return new OperationResult(true, $"Chain замінено, блоків: {currentCount} -> {chain.Count}");
        }

        public List<TransactionRejection> RevalidateMempool()
        {
            var removed = new List<TransactionRejection>();
            var remaining = new List<Transaction>();
            var confirmedIds = GetConfirmedIds();
            var balances = BlockChain.GetBalances();

            foreach (var transaction in BlockChain.Mempool.OrderBy(transaction => transaction.CreatedAt))
            {
                string? reason = GetPendingError(transaction, confirmedIds, balances);
                if (reason != null)
                {
                    removed.Add(new TransactionRejection(transaction.Id, reason));
                    continue;
                }

                balances[transaction.From] -= transaction.Amount + transaction.Fee;
                remaining.Add(transaction);
            }

            BlockChain.Mempool = remaining;
            return removed;
        }

        public NodeStatistics GetStatistics(int peersCount)
        {
            int nextBlock = BlockChain.Chain.Count;

            return new NodeStatistics
            {
                Blocks = BlockChain.Chain.Count,
                Transactions = BlockChain.Chain.Sum(block => block.Transactions.Count),
                MempoolCount = BlockChain.Mempool.Count,
                PendingFees = BlockChain.Mempool.Sum(transaction => transaction.Fee),
                AverageMiningTime = _miningTimes.Count == 0 ? null : TimeSpan.FromMilliseconds(_miningTimes.Average(time => time.TotalMilliseconds)),
                CurrentMiningReward = BlockChain.GetMiningReward(nextBlock),
                NextHalvingBlock = GetNextHalvingBlock(nextBlock),
                PeersCount = peersCount
            };
        }

        private string? GetAddError(Transaction transaction)
        {
            if (string.IsNullOrWhiteSpace(transaction.Id) || string.IsNullOrWhiteSpace(transaction.From) || string.IsNullOrWhiteSpace(transaction.To))
                return "Invalid data";

            if (!Enum.IsDefined(transaction.Type) || transaction.Type == TransactionType.Coinbase || transaction.Amount <= 0 || transaction.Fee < 0)
                return "Invalid data";

            if (BlockChain.Mempool.Any(pending => pending.Id == transaction.Id) || GetConfirmedIds().Contains(transaction.Id))
                return "Duplicate";

            if (IsExpired(transaction))
                return "Expired";

            if (transaction.CreatedAt > _clock() + TimeSpan.FromMinutes(1))
                return "Invalid creation time";

            if (!_signatureService.VerifySender(transaction))
                return "Invalid signature";

            if (BlockChain.Mempool.Count >= MaxMempoolTransactions)
                return "Mempool full";

            if (BlockChain.GetAvailableBalance(transaction.From) < transaction.Amount + transaction.Fee)
                return "Insufficient balance";

            return null;
        }

        private string? GetPendingError(Transaction transaction, HashSet<string> confirmedIds, Dictionary<string, decimal> balances)
        {
            if (confirmedIds.Contains(transaction.Id))
                return "Already confirmed";

            if (IsExpired(transaction))
                return "Expired";

            if (!_signatureService.VerifySender(transaction))
                return "Invalid signature";

            if (balances.GetValueOrDefault(transaction.From) < transaction.Amount + transaction.Fee)
                return "Insufficient balance";

            return null;
        }

        private bool IsExpired(Transaction transaction)
        {
            return transaction.CreatedAt == null || _clock() - transaction.CreatedAt > MaxWaitingTime;
        }

        private HashSet<string> GetConfirmedIds()
        {
            return BlockChain.Chain
                .SelectMany(block => block.Transactions)
                .Select(transaction => transaction.Id)
                .ToHashSet();
        }

        private int? GetNextHalvingBlock(int blockIndex)
        {
            decimal current = BlockChain.GetMiningReward(blockIndex);
            if (current == BlockChain.GetMiningReward(int.MaxValue))
                return null;

            while (BlockChain.GetMiningReward(blockIndex) == current)
                blockIndex++;

            return blockIndex;
        }
    }
}
