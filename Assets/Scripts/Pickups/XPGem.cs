using UnityEngine;
using TankGame.Core;
using TankGame.Data;

namespace TankGame.Pickups
{
    /// <summary>Кристалл опыта: притягивается к игроку в радиусе магнита.</summary>
    public class XPGem : PooledEntity
    {
        SpriteRenderer sr;
        float value;
        float baseScale = 1f;
        float vel;
        float bob;

        public static GameObject CreateFactoryTarget()
        {
            var go = new GameObject("XPGem");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("gem_xp");
            sr.sortingOrder = 3;
            go.AddComponent<XPGem>();
            return go;
        }

        public static void Spawn(Vector3 pos, float value)
        {
            var go = Pools.Get("gem");
            go.GetComponent<XPGem>().Init(pos, value);
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            poolKey = "gem";
        }

        void Init(Vector3 pos, float v)
        {
            transform.position = pos + (Vector3)(Random.insideUnitCircle * 0.25f);
            value = v;
            baseScale = Mathf.Clamp(0.8f + v * 0.04f, 0.8f, 1.4f);
            vel = 0f;
            bob = Random.value * 6.28f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            var player = gm != null ? gm.Player : null;
            if (player == null || player.IsDead) return;

            Vector2 d = player.transform.position - transform.position;
            float dist = d.magnitude;
            float magnet = gm.Stats.Get(StatType.MagnetRadius);

            if (dist < magnet)
            {
                vel = Mathf.Min(vel + Time.deltaTime * 40f, 22f);
                transform.position += (Vector3)(d / Mathf.Max(dist, 0.01f) * vel * Time.deltaTime);
            }

            if (dist < 0.45f)
            {
                gm.AddXp(value);
                ReturnToPool();
                return;
            }

            bob += Time.deltaTime * 3f;
            float s = baseScale * (0.92f + 0.08f * Mathf.Sin(bob));
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
