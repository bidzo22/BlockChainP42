using System.Text.Json;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class MerkleService
    {
        private readonly HashingService _hashingService = new HashingService();

        public string ComputeRoot(List<Transaction> transactions)
        {
            if (transactions.Count == 0)
                return string.Empty;

            var level = transactions.Select(HashTransaction).ToList();
            while (level.Count > 1)
                level = BuildNextLevel(level);

            return level[0];
        }

        public List<string>? GenerateMerkleProof(Block block, string transactionId)
        {
            int index = block.Transactions.FindIndex(transaction => transaction.Id == transactionId);
            if (index == -1)
                return null;

            var proof = new List<string>();
            var level = block.Transactions.Select(HashTransaction).ToList();

            while (level.Count > 1)
            {
                int neighbor = index % 2 == 0 ? index + 1 : index - 1;
                if (neighbor < level.Count)
                    proof.Add(level[neighbor]);

                level = BuildNextLevel(level);
                index /= 2;
            }

            return proof;
        }

        public bool VerifyMerkleProof(Transaction transaction, List<string> proof, string merkleRoot)
        {
            string hash = HashTransaction(transaction);

            foreach (string neighbor in proof)
                hash = HashPair(hash, neighbor);

            return hash == merkleRoot;
        }

        private List<string> BuildNextLevel(List<string> level)
        {
            var next = new List<string>();

            for (int i = 0; i < level.Count; i += 2)
            {
                if (i + 1 < level.Count)
                    next.Add(HashPair(level[i], level[i + 1]));
                else
                    next.Add(level[i]);
            }

            return next;
        }

        private string HashTransaction(Transaction transaction)
        {
            return _hashingService.ComputeSha256("leaf:" + JsonSerializer.Serialize(transaction));
        }

        private string HashPair(string first, string second)
        {
            return string.CompareOrdinal(first, second) <= 0
                ? _hashingService.ComputeSha256("node:" + first + second)
                : _hashingService.ComputeSha256("node:" + second + first);
        }
    }
}
