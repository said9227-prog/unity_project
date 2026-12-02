using System.Collections.Generic;
using UnityEngine;

namespace TankCommander
{
    /// <summary>Generic prefab pool used for projectiles and explosion/muzzle effects.</summary>
    public class ObjectPool : MonoBehaviour
    {
        static ObjectPool instance;

        readonly Dictionary<GameObject, Queue<GameObject>> pools = new Dictionary<GameObject, Queue<GameObject>>();
        readonly Dictionary<GameObject, GameObject> origin = new Dictionary<GameObject, GameObject>();

        static ObjectPool Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("ObjectPool");
                    instance = go.AddComponent<ObjectPool>();
                }
                return instance;
            }
        }

        GameObject Create(GameObject prefab)
        {
            var go = Instantiate(prefab, transform);
            go.SetActive(false);
            origin[go] = prefab;
            return go;
        }

        Queue<GameObject> QueueFor(GameObject prefab)
        {
            Queue<GameObject> q;
            if (!pools.TryGetValue(prefab, out q))
            {
                q = new Queue<GameObject>();
                pools[prefab] = q;
            }
            return q;
        }

        public static void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null) return;
            var p = Instance;
            var q = p.QueueFor(prefab);
            for (int i = q.Count; i < count; i++) q.Enqueue(p.Create(prefab));
        }

        public static GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            var p = Instance;
            var q = p.QueueFor(prefab);
            GameObject go = null;
            while (q.Count > 0 && go == null) go = q.Dequeue();
            if (go == null) go = p.Create(prefab);
            go.transform.SetPositionAndRotation(position, rotation);
            go.SetActive(true);
            return go;
        }

        public static void Release(GameObject go)
        {
            if (go == null) return;
            if (instance == null) { Destroy(go); return; }
            GameObject prefab;
            if (!instance.origin.TryGetValue(go, out prefab)) { Destroy(go); return; }
            if (!go.activeSelf) return;
            go.SetActive(false);
            instance.QueueFor(prefab).Enqueue(go);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
