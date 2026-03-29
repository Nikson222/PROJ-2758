using System.Collections.Generic;
using _Scripts.Gameplay.Interfaces;

namespace _Scripts.Gameplay.Services
{
    public sealed class LevelViewRegistry : ILevelViewRegistry
    {
        private readonly List<IRopeView> _views = new List<IRopeView>();

        public int Count => _views.Count;

        public void Clear()
        {
            _views.Clear();
        }

        public void Add(IRopeView view)
        {
            _views.Add(view);
        }

        public IRopeView[] GetAll()
        {
            return _views.ToArray();
        }

        public void RemoveAt(int index)
        {
            if (!IsValidIndex(index))
            {
                return;
            }

            _views.RemoveAt(index);
        }

        public void ReplaceAt(int index, IRopeView view)
        {
            if (!IsValidIndex(index))
            {
                return;
            }

            _views[index] = view;
        }

        public void InsertAt(int index, IRopeView view)
        {
            if (index < 0)
            {
                index = 0;
            }

            if (index > _views.Count)
            {
                index = _views.Count;
            }

            _views.Insert(index, view);
        }

        private bool IsValidIndex(int index)
        {
            return index >= 0 && index < _views.Count;
        }
    }
}