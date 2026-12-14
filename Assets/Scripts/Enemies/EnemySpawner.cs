using System.Collections.Generic;
using UnityEngine;
using TankGame.Core;
using TankGame.Data;

namespace TankGame.Enemies
{
    /// <summary>
    /// Спавн врагов по расписанию: чем дольше забег, тем чаще и сильнее.
    /// Боссы появляются каждые 3 минуты и чередуются.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        public CameraFollow cameraFollow;

        readonly List<EnemyData> regulars = new List<EnemyData>();
        readonly List<EnemyData> bosses = new List<EnemyData>();

        float nextSpawnTime = 1f;
        float nextBossTime = 180f;
        int bossIndex;
        const int ActiveCap = 140;

        void Start()
        {
            foreach (var d in Resources.LoadAll<EnemyData>("Data"))
            {
                if (d == null) continue;
                if (d.isBoss) bosses.Add(d);
                else regulars.Add(d);
            }
            regulars.Sort((a, b) => a.startTime.CompareTo(b.startTime));
            Pools.Register("enemy", Enemy.CreateFactoryTarget, transform, 20);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != RunState.Playing) return;
            float t = gm.RunTime;

            if (t >= nextSpawnTime)
            {
                float interval = Mathf.Max(0.30f, 1.15f - t * 0.0013f);
                nextSpawnTime = t + interval;
                if (gm.Enemies.Count < ActiveCap)
                {
                    int batch = Mathf.Min(6, 1 + (int)(t / 75f));
                    for (int i = 0; i < batch; i++) SpawnRegular(t);
                }
            }

            if (t >= nextBossTime)
            {
                nextBossTime += 180f;
                SpawnBoss();
            }
        }

        void SpawnRegular(float t)
        {
            float total = 0f;
            for (int i = 0; i < regulars.Count; i++)
                if (regulars[i].startTime <= t) total += regulars[i].weight;
            if (total <= 0f) return;

            float r = Random.value * total;
            EnemyData pick = null;
            for (int i = 0; i < regulars.Count; i++)
            {
                if (regulars[i].startTime > t) continue;
                r -= regulars[i].weight;
                if (r <= 0f) { pick = regulars[i]; break; }
            }
            if (pick == null) return;

            Spawn(pick, 1f, false);
        }

        void SpawnBoss()
        {
            if (bosses.Count == 0) return;
            var data = bosses[bossIndex % bosses.Count];
            bossIndex++;
            // каждый следующий босс заметно толще
            Spawn(data, 1f + (bossIndex - 1) * 0.8f, true);
        }

        /// <summary>Свежий враг рядом с игроком — замена исчезнувшему (анти-кайтинг).</summary>
        public void SpawnReplacement() => SpawnRegular(GameManager.Instance.RunTime);

        void Spawn(EnemyData data, float extraHpMult, bool isBoss)
        {
            float minutes = GameManager.Instance.RunTime / 60f;
            // Увеличено в 2 раза быстрее (к 10й ~3×), опыт без изменений
            float hpMult = (1f + minutes * 0.5f) * extraHpMult;
            float dmgMult = 1f + minutes * 0.4f;

            var go = Pools.Get("enemy");
            var enemy = go.GetComponent<Enemy>();
            enemy.Init(data, GetSpawnPosition(), hpMult, dmgMult);
            if (isBoss) GameManager.Instance.NotifyBossSpawned(enemy);
        }

        Vector3 GetSpawnPosition()
        {
            float ang = Random.value * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            Vector3 center = GameManager.Instance.Player.transform.position;
            Vector3 pos = center + (Vector3)(dir * cameraFollow.SpawnRadius);
            // Кламп спавна в границы карты
            const float MAP_BOUND = 198f;
            pos.x = Mathf.Clamp(pos.x, -MAP_BOUND, MAP_BOUND);
            pos.y = Mathf.Clamp(pos.y, -MAP_BOUND, MAP_BOUND);
            return pos;
        }
    }
}
