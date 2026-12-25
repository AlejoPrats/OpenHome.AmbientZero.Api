namespace AmbientZero.Data.Transactions
{
    public interface ITransactionScope
    {
        void Execute(Action action);
    }
}
