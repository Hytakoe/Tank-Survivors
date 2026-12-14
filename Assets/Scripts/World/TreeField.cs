using System.Collections.Generic;
using UnityEngine;
using TankGame.Core;

namespace TankGame.World
{
    /// <summary>Генерирует деревья по карте с минимальным расстоянием между ними и хранит их для коллизий.</summary>
    public class TreeField : MonoBehaviour
    {
        public static TreeField Instance { get; private set; }

        readonly List<Tree> trees = new List<Tree>();

        // Пространственная сетка для быстрого поиска деревьев вблизи объекта
        const float CellSize = 12f;
        readonly Dictionary<Vector2Int, List<Tree>> grid = new Dictionary<Vector2Int, List<Tree>>();

        // === Параметры генерации (настраивай здесь) ===
        const int TreeCount = 120;             // сколько деревьев попытаться разместить
        const float MinDistance = 6f;         // минимальное расстояние между деревьями (юниты)
        const float FieldRadius = 190f;        // радиус карты (чуть меньше 400/2)
        const float ClearRadius = 12f;         // чистая зона вокруг старта игрока
        const float TreeScaleMin = 0.8f;
        const float TreeScaleMax = 1.3f;
        const float TrunkCollisionRadius = 0.3f;  // радиус коллизии ствола (до масштабирования)
        const float FoliageVisualRadius = 3.5f;   // радиус листвы для прозрачности (до масштабирования)

        void Awake()
        {
            Instance = this;
        }

        static Vector2Int CellOf(Vector2 pos) =>
            new Vector2Int(Mathf.FloorToInt(pos.x / CellSize), Mathf.FloorToInt(pos.y / CellSize));

        public void Generate()
        {
            // Имена спрайтов: поменяй, если твои файлы называются иначе
            var trunkSprite = SpriteAtlas.Get("tree_trunk");
            var foliageSprite = SpriteAtlas.Get("tree_foliage");
            if (trunkSprite == null || foliageSprite == null)
            {
                Debug.LogError("[TreeField] Спрайты tree_trunk / tree_foliage не найдены в Resources/Art.");
                return;
            }

            var placed = new List<Vector2>();
            int attempts = 0;
            while (trees.Count < TreeCount && attempts < TreeCount * 30)
            {
                attempts++;
                Vector2 pos = Random.insideUnitCircle * FieldRadius;

                // Чистая зона вокруг старта игрока
                if (pos.sqrMagnitude < ClearRadius * ClearRadius) continue;

                // Проверка минимального расстояния до уже размещённых деревьев
                bool tooClose = false;
                for (int i = 0; i < placed.Count; i++)
                {
                    if ((placed[i] - pos).sqrMagnitude < MinDistance * MinDistance)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                float scale = Random.Range(TreeScaleMin, TreeScaleMax);
                var tree = Tree.Create(pos, trunkSprite, foliageSprite, scale,
                    TrunkCollisionRadius, FoliageVisualRadius);
                trees.Add(tree);
                placed.Add(pos);

                // Добавляем в сетку
                var cell = CellOf(pos);
                if (!grid.TryGetValue(cell, out var list))
                {
                    list = new List<Tree>();
                    grid[cell] = list;
                }
                list.Add(tree);
            }

            Debug.Log("[TreeField] Размещено деревьев: " + trees.Count);
        }

        /// <summary>Случайное дерево в радиусе radius от точки (для спавна аптечек). null — не нашлось.</summary>
        public Tree RandomTreeNear(Vector3 center, float radius)
        {
            Tree pick = null;
            int found = 0;
            float sqRadius = radius * radius;
            for (int i = 0; i < trees.Count; i++)
            {
                float sq = ((Vector2)trees[i].transform.position - (Vector2)center).sqrMagnitude;
                if (sq <= sqRadius)
                {
                    found++;
                    if (Random.value < 1f / found) pick = trees[i]; // резервуарная выборка
                }
            }
            return pick;
        }

        /// <summary>Выталкивает объект из деревьев вблизи него.</summary>
        public void PushOut(Transform t, float objectRadius)
        {
            Vector2 pos = t.position;
            var center = CellOf(pos);
            // Проверяем 3×3 ячейки вокруг объекта
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (!grid.TryGetValue(new Vector2Int(center.x + dx, center.y + dy), out var list)) continue;
                    for (int i = 0; i < list.Count; i++)
                    {
                        var tree = list[i];
                        Vector2 toObj = pos - (Vector2)tree.transform.position;
                        float minDist = tree.CollisionRadius + objectRadius;
                        float sq = toObj.sqrMagnitude;
                        if (sq < minDist * minDist && sq > 0.0001f)
                        {
                            float dist = Mathf.Sqrt(sq);
                            pos = (Vector2)tree.transform.position + toObj / dist * minDist;
                        }
                    }
                }
            t.position = pos;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            Vector2 playerPos = gm.Player.transform.position;

            // Прозрачность листвы: если игрок под кроной — делаем листву на 90% прозрачной
            for (int i = 0; i < trees.Count; i++)
            {
                var tree = trees[i];
                float sq = ((Vector2)tree.transform.position - playerPos).sqrMagnitude;
                tree.SetFoliageTransparent(sq < tree.FoliageRadius * tree.FoliageRadius);
            }
        }
    }
}