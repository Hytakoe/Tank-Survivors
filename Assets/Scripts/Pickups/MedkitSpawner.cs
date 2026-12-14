using UnityEngine;
using TankGame.Core;
using TankGame.World;

namespace TankGame.Pickups
{
    /// <summary>
    /// Периодически кладёт аптечки под деревья рядом с игроком (максимум 3 одновременно).
    /// </summary>
    public class MedkitSpawner : MonoBehaviour
    {
        const float Interval = 40f;
        const int MaxActive = 3;
        const float NearPlayerRadius = 16f;

        float timer = 20f; // первая аптечка появляется быстро

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State != RunState.Playing || gm.Player == null) return;
            if (MedkitPickup.ActiveCount >= MaxActive) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = Interval;

            Vector3 center = gm.Player.transform.position;
            Vector3 pos;

            // предпочитаем дерево поблизости — аптечка «под деревом»,
            // но со смещением от ствола к кроне, чтобы её можно было подобрать
            var tree = TreeField.Instance != null ? TreeField.Instance.RandomTreeNear(center, NearPlayerRadius) : null;
            if (tree != null)
            {
                // CollisionRadius — радиус ствола с учётом масштаба.
                // FoliageRadius — радиус листвы. Спавним в кольце между стволом и кроной.
                float trunkR = tree.CollisionRadius;
                float foliageR = tree.FoliageRadius;
                float r = trunkR + (foliageR - trunkR) * Random.Range(0.4f, 0.9f);
                Vector2 offset = Random.insideUnitCircle.normalized * r;
                pos = tree.transform.position + (Vector3)offset;
            }
            else
            {
                pos = center + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(3f, 6f));
            }

            MedkitPickup.Spawn(pos);
        }
    }
}
