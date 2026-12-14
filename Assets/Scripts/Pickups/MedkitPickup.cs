using UnityEngine;
using TankGame.Core;

namespace TankGame.Pickups
{
    /// <summary>Аптечка: восстанавливает 25% прочности при касании.</summary>
    public class MedkitPickup : PooledEntity
    {
        public static int ActiveCount { get; private set; }
        const float HealFraction = 0.25f;

        SpriteRenderer sr;
        float bob;

        public static GameObject CreateFactoryTarget()
        {
            var go = new GameObject("Medkit");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("medkit");
            sr.sortingOrder = 6;
            go.AddComponent<MedkitPickup>();
            return go;
        }

        public static void Spawn(Vector3 pos)
        {
            var go = Pools.Get("medkit");
            go.GetComponent<MedkitPickup>().Init(pos);
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            poolKey = "medkit";
        }

        void OnEnable() { ActiveCount++; }
        void OnDisable() { ActiveCount = Mathf.Max(0, ActiveCount - 1); }

        void Init(Vector3 pos)
        {
            transform.position = pos;
            transform.localScale = Vector3.one;
            bob = Random.value * 6.28f;
        }

        void Update()
        {
            bob += Time.deltaTime * 3f;
            transform.localScale = Vector3.one * (0.9f + 0.08f * Mathf.Sin(bob));

            var gm = GameManager.Instance;
            var player = gm != null ? gm.Player : null;
            if (player == null || player.IsDead) return;

            float dist = ((Vector2)(player.transform.position - transform.position)).magnitude;
            if (dist < 0.75f)
            {
                float healed = player.Heal(player.MaxHp * HealFraction);
                gm.UI.ShowToast(LocalizationManager.T("toast_medkit", Mathf.RoundToInt(healed)));
                ReturnToPool();
            }
        }
    }
}
