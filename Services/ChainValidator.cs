using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class ChainValidator
    {
        private readonly SignatureService _signatureService = new SignatureService();
        private readonly string _genesisHash = new BlockChainService().Chain[0].Hash;

        public string? GetError(List<Block> chain)
        {
            if (chain.Count == 0 || chain.Any(IsIncomplete))
                return "ланцюг порожній або містить неповні дані";

            if (chain[0].Hash != _genesisHash)
                return "Genesis Block не збігається";

            var checkedChain = new BlockChainService { Chain = chain };
            var transactionIds = new HashSet<string>();

            for (int i = 0; i < chain.Count; i++)
            {
                if (chain[i].Index != i)
                    return $"Block #{i}: неправильний Index {chain[i].Index}";

                string? error = checkedChain.GetBlockError(i);
                if (error != null)
                    return $"Block #{i}: {error}";

                foreach (var transaction in chain[i].Transactions)
                {
                    if (!transactionIds.Add(transaction.Id))
                        return $"Block #{i}: Transaction Id {transaction.Id} повторюється";

                    if (transaction.Type != TransactionType.Coinbase && !_signatureService.VerifySender(transaction))
                        return $"Block #{i}: транзакція {transaction.Id} має невалідний підпис";
                }
            }

            return checkedChain.ValidateEconomy(out string message) ? null : message.Replace("\n", ". ");
        }

        private bool IsIncomplete(Block? block)
        {
            return block?.Transactions == null || block.Transactions.Any(transaction =>
                transaction == null
                || string.IsNullOrWhiteSpace(transaction.Id)
                || string.IsNullOrWhiteSpace(transaction.From)
                || string.IsNullOrWhiteSpace(transaction.To));
        }
    }
}
