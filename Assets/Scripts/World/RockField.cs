using System.Collections.Generic;
using UnityEngine;
using TankGame.Core;

namespace TankGame.World
{
    /// <summary>Генерирует камни по карте с проверкой дистанции до деревьев и других камней.</summary>
    public class RockField : MonoBehaviour
    {
        public static RockField Instance { get; private set; }

        readonly List<Rock> rocks = new List<Rock>();

        const float CellSize = 12f;
        readonly Dictionary<Vector2Int, List<Rock>> grid = new Dictionary<Vector2Int, List<Rock>>();

        // === Параметры генерации — спрайт ×6, коллизия ×2 (уменьшена в 2 раза) ===
        const int RockCount = 90;
        const float MinDistanceRocks = 7f;
        const float MinDistanceToTrees = 7f;
        const float FieldRadius = 190f;
        const float ClearRadius = 12f;
        const float RockScaleMin = 4.2f; // 0.7×6
        const float RockScaleMax = 7.5f; // 1.25×6
        const float RockCollisionRadius = 0.15f; // был 0.30 → /2

        void Awake()
        {
            Instance = this;
        }

        static Vector2Int CellOf(Vector2 pos) =>
            new Vector2Int(Mathf.FloorToInt(pos.x / CellSize), Mathf.FloorToInt(pos.y / CellSize));

        public void Generate()
        {
            var rockSprite = SpriteAtlas.Get("rock");
            if (rockSprite == null)
            {
                Debug.LogError("[RockField] Спрайт rock не найден в Resources/Art.");
                return;
            }

            // Собираем позиции деревьев, чтобы не ставить камни на них
            var treeField = TreeField.Instance;
            var treePositions = new List<Vector2>();
            if (treeField != null)
            {
                // TreeField хранит trees приватно, но можем получить через поиск в сцене
                foreach (var tree in FindObjectsByType<Tree>(FindObjectsSortMode.None))
                    treePositions.Add(tree.transform.position);
            }

            var placed = new List<Vector2>();
            int attempts = 0;
            int target = RockCount;
            while (rocks.Count < target && attempts < target * 40)
            {
                attempts++;
                Vector2 pos = Random.insideUnitCircle * FieldRadius;

                if (pos.sqrMagnitude < ClearRadius * ClearRadius) continue;

                bool tooClose = false;
                // к камням
                for (int i = 0; i < placed.Count; i++)
                {
                    if ((placed[i] - pos).sqrMagnitude < MinDistanceRocks * MinDistanceRocks) { tooClose = true; break; }
                }
                if (tooClose) continue;

                // к деревьям
                for (int i = 0; i < treePositions.Count; i++)
                {
                    if ((treePositions[i] - pos).sqrMagnitude < MinDistanceToTrees * MinDistanceToTrees) { tooClose = true; break; }
                }
                if (tooClose) continue;

                float scale = Random.Range(RockScaleMin, RockScaleMax);
                var rock = Rock.Create(pos, rockSprite, scale, RockCollisionRadius);
                rocks.Add(rock);
                placed.Add(pos);

                var cell = CellOf(pos);
                if (!grid.TryGetValue(cell, out var list))
                {
                    list = new List<Rock>();
                    grid[cell] = list;
                }
                list.Add(rock);
            }

            Debug.Log("[RockField] Размещено камней: " + rocks.Count);
        }

        /// <summary>Выталкивает объект из камней вблизи него.</summary>
        public void PushOut(Transform t, float objectRadius)
        {
            Vector2 pos = t.position;
            var center = CellOf(pos);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (!grid.TryGetValue(new Vector2Int(center.x + dx, center.y + dy), out var list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var rock = list[i];
                        Vector2 toObj = pos - (Vector2)rock.transform.position;
                        float minDist = rock.CollisionRadius + objectRadius;
                        float sq = toObj.sqrMagnitude;
                        if (sq < minDist * minDist && sq > 0.0001f)
                        {
                            float dist = Mathf.Sqrt(sq);
                            pos = (Vector2)rock.transform.position + toObj / dist * minDist;
                        }
                    }
                }
            t.position = pos;
        }
    }
}
