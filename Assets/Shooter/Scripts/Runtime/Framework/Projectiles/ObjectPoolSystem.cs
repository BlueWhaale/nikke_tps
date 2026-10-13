using UnityEngine;
using System.Collections.Generic;

namespace Blocks.Gameplay.Shooter
{
    public class ObjectPoolSystem : MonoBehaviour
    {
        public static readonly Dictionary<GameObject, ObjectPoolSystem> ExistingPoolSystems = new Dictionary<GameObject, ObjectPoolSystem>();
        public List<GameObject> prefabs = new List<GameObject>();
        public int objectPoolSize = 50;
        private readonly Dictionary<GameObject, Stack<GameObject>> pools = new Dictionary<GameObject, Stack<GameObject>>();
        private readonly Dictionary<GameObject, GameObject> sources = new Dictionary<GameObject, GameObject>();

        private void Awake()
        {
            foreach (var prefab in prefabs)
            {
                if (prefab == null || ExistingPoolSystems.ContainsKey(prefab)) continue;
                ExistingPoolSystems[prefab] = this;
                pools[prefab] = new Stack<GameObject>();
                for (int i = 0; i < objectPoolSize; i++) ReturnToPool(CreateInstance(prefab));
            }
        }

        private GameObject CreateInstance(GameObject prefab)
        {
            var instance = Instantiate(prefab, transform);
            sources[instance] = prefab;
            instance.GetComponent<ModularProjectile>()?.SetPool(this);
            return instance;
        }

        public GameObject GetInstance(GameObject prefab)
        {
            GameObject instance = pools.TryGetValue(prefab, out var pool) && pool.Count > 0 ? pool.Pop() : CreateInstance(prefab);
            instance.transform.SetParent(null, true);
            instance.SetActive(true);
            return instance;
        }

        public void ReturnToPool(GameObject instance)
        {
            if (!sources.TryGetValue(instance, out var prefab)) { Destroy(instance); return; }
            if (!pools.TryGetValue(prefab, out var pool)) pools[prefab] = pool = new Stack<GameObject>();
            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
            if (!pool.Contains(instance)) pool.Push(instance);
        }

        private void OnDestroy()
        {
            foreach (var prefab in prefabs)
                if (prefab != null && ExistingPoolSystems.TryGetValue(prefab, out var pool) && pool == this) ExistingPoolSystems.Remove(prefab);
            foreach (var instance in sources.Keys) if (instance != null) Destroy(instance);
        }
    }
}
