using UnityEngine;
using TankGame.Core;
using TankGame.Player;

namespace TankGame.Combat
{
    /// <summary>Снаряд врага из пула: летит по прямой в точку выстрела, бьёт игрока при касании.</summary>
    public class EnemyShot : PooledEntity
    {
        Vector2 velocity;
        float damage;
        float life;
        const float Lifetime = 5f;
        const float HitRadius = 0.4f;

        SpriteRenderer sr;

        public static GameObject CreateFactoryTarget()
        {
            var go = new GameObject("EnemyShot");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("bullet");
            sr.sortingOrder = 14;
            go.AddComponent<EnemyShot>();
            return go;
        }

        public static void Spawn(Vector3 pos, Vector2 dir, float speed, float damage)
        {
            var go = Pools.Get("enemyShot");
            go.GetComponent<EnemyShot>().Init(pos, dir * speed, damage);
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            poolKey = "enemyShot";
            sr.color = new Color(1f, 0.45f, 0.35f); // вражеские снаряды — красные
        }

        void Init(Vector3 pos, Vector2 vel, float dmg)
        {
            transform.position = pos;
            transform.localScale = Vector3.one * 0.8f;
            velocity = vel;
            damage = dmg;
            life = Lifetime;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            transform.position += (Vector3)(velocity * dt);
            life -= dt;

            var gm = GameManager.Instance;
            var player = gm != null ? gm.Player : null;
            if (player == null || player.IsDead) { if (life <= 0f) ReturnToPool(); return; }

            float sq = ((Vector2)(player.transform.position - transform.position)).sqrMagnitude;
            if (sq < HitRadius * HitRadius)
            {
                player.TakeDamage(damage);
                ReturnToPool();
                return;
            }
            if (life <= 0f) ReturnToPool();
        }
    }
}
