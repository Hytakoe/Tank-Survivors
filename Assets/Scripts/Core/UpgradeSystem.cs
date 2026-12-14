using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TankGame.Data;

namespace TankGame.Core
{
    /// <summary>Выбор трёх улучшений при повышении уровня: взвешенно по редкости, без повторов в одной выдаче.</summary>
    public static class UpgradeSystem
    {
        static Dictionary<string, int> taken = new Dictionary<string, int>();
        static List<UpgradeData> pool;
        static UpgradeData fallback;

        public static void Reset()
        {
            taken = new Dictionary<string, int>();
            pool = null;
        }

        static void EnsurePool()
        {
            if (pool != null) return;
            pool = new List<UpgradeData>(Resources.LoadAll<UpgradeData>("Data"));
            pool.RemoveAll(u => u == null);
        }

        static UpgradeData Fallback
        {
            get
            {
                if (fallback == null)
                {
                    fallback = ScriptableObject.CreateInstance<UpgradeData>();
                    fallback.id = "_repair";
                    fallback.titleRu = "Полевой ремонт";
                    fallback.titleEn = "Field Repair";
                    fallback.titleTr = "Saha Onarımı";
                    fallback.descRu = "Усилить корпус на 40 прочности";
                    fallback.descEn = "Reinforce hull by 40 HP";
                    fallback.descTr = "Gövdeyi 40 Can güçlendir";
                    fallback.rarity = Rarity.Common;
                    fallback.maxStacks = int.MaxValue;
                    fallback.mods = new List<StatMod> { new StatMod(StatType.MaxHp, 40f) };
                }
                return fallback;
            }
        }

        public static int Stacks(string id) => taken.TryGetValue(id, out int v) ? v : 0;

        public static void MarkTaken(UpgradeData up)
        {
            taken.TryGetValue(up.id, out int v);
            taken[up.id] = v + 1;
        }

        public static List<UpgradeData> RollChoices(int count)
        {
            EnsurePool();
            var result = new List<UpgradeData>();
            var available = pool.Where(u => Stacks(u.id) < u.maxStacks).ToList();

            for (int i = 0; i < count && available.Count > 0; i++)
            {
                float total = 0f;
                foreach (var u in available) total += RarityInfo.DropWeights[(int)u.rarity];

                float r = Random.value * total;
                UpgradeData pick = available[available.Count - 1];
                foreach (var u in available)
                {
                    r -= RarityInfo.DropWeights[(int)u.rarity];
                    if (r <= 0f) { pick = u; break; }
                }
                result.Add(pick);
                available.Remove(pick);
            }

            while (result.Count < count) result.Add(Fallback);
            return result;
        }
    }
}
