using System.Collections.Generic;
using UnityEngine;

namespace SpartaDefense.Pooling
{
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _items = new Stack<T>();

        public ObjectPool(T prefab, int initialSize, Transform parent)
        {
            _prefab = prefab;
            _parent = parent;

            for (int i = 0; i < initialSize; i++)
            {
                T item = CreateItem();
                Release(item);
            }
        }

        public T Get()
        {
            T item = _items.Count > 0 ? _items.Pop() : CreateItem();
            item.gameObject.SetActive(true);

            if (item is IPoolable poolable)
            {
                poolable.OnSpawned();
            }

            return item;
        }

        public void Release(T item)
        {
            if (item == null)
            {
                return;
            }

            if (item is IPoolable poolable)
            {
                poolable.OnDespawned();
            }

            item.gameObject.SetActive(false);
            item.transform.SetParent(_parent);
            _items.Push(item);
        }

        private T CreateItem()
        {
            T item = Object.Instantiate(_prefab, _parent);
            item.gameObject.SetActive(false);
            return item;
        }
    }
}
