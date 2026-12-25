namespace AmbientZero.Service.Interfaces
{
    public interface ITemporalJsonService<T>
    {
        void UpdateState(T newState);
        void SaveBackground();
    }
}
