using System.Collections.Generic;
using UnityEngine;

namespace LostInFolds.Combat
{
    /// <summary>
    /// Lightweight, WebGL-safe generic object pool for Unity Component prefabs.
    /// Avoids steady-state Instantiate/Destroy GC churn for high-frequency projectiles.
    /// </summary>
    public sealed class SimpleObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _available;
        private readonly HashSet<int> _pooledIds;

        public int AvailableCount => _available.Count;

        public SimpleObjectPool(T prefab, int prewarmCount = 0, Transform parent = null)
        {
            _prefab = prefab;
            _parent = parent;
            _available = new Stack<T>(prewarmCount > 0 ? prewarmCount : 8);
            _pooledIds = new HashSet<int>();

            if (prewarmCount > 0 && _prefab != null)
            {
                Prewarm(prewarmCount);
            }
        }

        public void Prewarm(int count)
        {
            if (_prefab == null || count <= 0)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                T instance = CreateInstance();
                if (instance == null)
                {
                    break;
                }

                instance.gameObject.SetActive(false);
                _available.Push(instance);
                _pooledIds.Add(instance.GetInstanceID());
            }
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            while (_available.Count > 0)
            {
                T candidate = _available.Pop();
                if (candidate == null)
                {
                    continue;
                }

                _pooledIds.Remove(candidate.GetInstanceID());
                Transform candidateTransform = candidate.transform;
                candidateTransform.SetPositionAndRotation(position, rotation);
                candidate.gameObject.SetActive(true);
                return candidate;
            }

            if (_prefab == null)
            {
                return null;
            }

            T created = Object.Instantiate(_prefab, position, rotation, _parent);
            created.gameObject.SetActive(true);
            return created;
        }

        public void Release(T item)
        {
            if (item == null)
            {
                return;
            }

            int id = item.GetInstanceID();
            if (_pooledIds.Contains(id))
            {
                return;
            }

            item.gameObject.SetActive(false);
            if (_parent != null && item.transform.parent != _parent)
            {
                item.transform.SetParent(_parent, false);
            }

            _available.Push(item);
            _pooledIds.Add(id);
        }

        public void Clear()
        {
            while (_available.Count > 0)
            {
                T item = _available.Pop();
                if (item != null)
                {
                    Object.Destroy(item.gameObject);
                }
            }

            _pooledIds.Clear();
        }

        private T CreateInstance()
        {
            if (_prefab == null)
            {
                return null;
            }

            return Object.Instantiate(_prefab, _parent);
        }
    }
}
