namespace _Scripts.Gameplay.Interfaces
{
    public interface ILevelViewRegistry
    {
        void Clear();
        void Add(IRopeView view);
        IRopeView[] GetAll();
        void RemoveAt(int index);
        int Count { get; }
        void ReplaceAt(int index, IRopeView view);
        void InsertAt(int index, IRopeView view);
    }
}