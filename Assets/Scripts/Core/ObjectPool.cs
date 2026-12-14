using System;
using System.Collections.Generic;
using UnityEngine;

namespace TankGame.Core
{
    public class GameObjectPool
    {
        readonly Func<GameObject> factory;
        readonly Transform root;
        readonly Stack<GameObject> free = new Stack<GameObject>();

        public GameObjectPool(Func<GameObject> factory, Transform root, int prewarm = 0)
        {
            this.factory = factory;
            this.root = root;
            for (int i = 0; i < prewarm; i++)
            {
                var go = factory();
                go.SetActive(false);
                go.transform.SetParent(root, false);
                free.Push(go);
            }
        }

        public GameObject Get()
        {
            GameObject go;
            if (free.Count > 0) go = free.Pop();
            else
            {
                go = factory();
                if (root != null) go.transform.SetParent(root, false);
            }
            go.SetActive(true);
            return go;
        }

        public void Release(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (root != null) go.transform.SetParent(root, false);
            free.Push(go);
        }
    }

    /// <summary>Реестр пулов по строковому ключу. Очищается при старте сцены в GameBootstrap.</summary>
    public static class Pools
    {
        static readonly Dictionary<string, GameObjectPool> pools = new Dictionary<string, GameObjectPool>();

        public static void Register(string key, Func<GameObject> factory, Transform root, int prewarm = 0)
            => pools[key] = new GameObjectPool(factory, root, prewarm);

        public static GameObject Get(string key) => pools[key].Get();

        public static void Release(string key, GameObject go) => pools[key].Release(go);

        public static void Reset() => pools.Clear();
    }

    /// <summary>Базовый компонент сущности из пула: знает свой ключ и умеет возвращаться.</summary>
    public class PooledEntity : MonoBehaviour
    {
        public string poolKey;
        public void ReturnToPool() => Pools.Release(poolKey, gameObject);
    }
}
