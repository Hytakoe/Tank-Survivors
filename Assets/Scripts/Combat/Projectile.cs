using System.Collections.Generic;
using UnityEngine;
using TankGame.Core;
using TankGame.Enemies;

namespace TankGame.Combat
{
    /// <summary>Снаряд: пробивает цели, при каждом пробитии устраивает взрыв (Вариант Б).</summary>
    public class Projectile : PooledEntity
    {
        Vector2 velocity;
        float damage;
        int pierceLeft;
        float blastRadius;
        float life;
        const float Radius = 0.18f;
        const float Lifetime = 3f;
        readonly List<Enemy> alreadyHit = new List<Enemy>();
        SpriteRenderer sr;

        public static GameObject CreateFactoryTarget()
        {
            var go = new GameObject("Projectile");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("bullet");
            sr.sortingOrder = 15;
            go.AddComponent<Projectile>();
            return go;
        }

        public static void Spawn(Vector3 pos, Vector2 vel, float damage, bool crit, int pierce, float blastRadius, float scaleMult = 1f)
        {
            var go = Pools.Get("projectile");
            var p = go.GetComponent<Projectile>();
            p.Init(pos, vel, damage, crit, pierce, blastRadius);
            if (Mathf.Abs(scaleMult - 1f) > 0.01f) p.transform.localScale *= scaleMult;
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            poolKey = "projectile";
        }

        void Init(Vector3 pos, Vector2 vel, float dmg, bool crit, int pierce, float blast)
        {
            transform.position = pos;
            transform.localScale = crit ? new Vector3(1.25f, 1.25f, 1f) : Vector3.one;
            velocity = vel;
            damage = dmg;
            pierceLeft = pierce;
            blastRadius = blast;
            life = Lifetime;
            alreadyHit.Clear();
            sr.color = crit ? new Color(1f, 0.72f, 0.3f) : Color.white;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            transform.position += (Vector3)(velocity * dt);
            life -= dt;
            if (life <= 0f) { ReturnToPool(); return; }

            var enemies = GameManager.Instance.Enemies;
            // Копируем список, чтобы избежать ArgumentOutOfRangeException при удалении врагов во время итерации
            var enemiesSnapshot = new List<Enemy>(enemies);
            for (int i = enemiesSnapshot.Count - 1; i >= 0; i--)
            {
                var e = enemiesSnapshot[i];
                if (e == null || !e.IsAlive || alreadyHit.Contains(e)) continue;
                Vector2 d = e.transform.position - transform.position;
                float rr = Radius + e.HitRadius;
                if (d.sqrMagnitude <= rr * rr)
                {
                    alreadyHit.Add(e);
                    e.TakeDamage(damage);

                    // Вариант Б: взрыв при каждом пробитии
                    if (blastRadius > 0f)
                        ExplodeAt(transform.position, e);

                    if (pierceLeft <= 0) { ReturnToPool(); return; }
                    pierceLeft--;
                }
            }
        }

        /// <summary>Взрыв в точке попадания: бьёт всех в радиусе, кроме прямого врага.</summary>
        void ExplodeAt(Vector2 center, Enemy directHit)
        {
            var enemies = GameManager.Instance.Enemies;
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var e = enemies[i];
                if (e == null || !e.IsAlive || e == directHit) continue;
                Vector2 d = (Vector2)e.transform.position - center;
                float reach = blastRadius + e.HitRadius;
                if (d.sqrMagnitude <= reach * reach)
                    e.TakeDamage(damage);
            }
            Explosion.Spawn(center, blastRadius);
        }
    }
}