using System.Collections.Generic;
using UnityEngine;
using TankGame.Data;

namespace TankGame.Core
{
    /// <summary>Каталог всех деталей танка из Resources/Data. Статичен, сбрасывается при старте сцены.</summary>
    public static class PartsCatalog
    {
        static List<TankPartData> all;

        public static List<TankPartData> All
        {
            get
            {
                if (all == null)
                    all = new List<TankPartData>(Resources.LoadAll<TankPartData>("Data"));
                return all;
            }
        }

        public static void Reset() => all = null;

        /// <summary>Стартовая деталь слота — «стандартный» архетип обычной редкости.</summary>
        public static TankPartData FindStarter(PartType type)
        {
            foreach (var p in All)
                if (p.partType == type && p.rarity == Rarity.Common && p.name.Contains("_standard_"))
                    return p;
            return null;
        }

        /// <summary>Случайная деталь редкости не ниже заданной (редкость разыгрывается по весам).</summary>
        public static TankPartData RollPart(Rarity minRarity = Rarity.Common)
        {
            float minutes = GameManager.Instance != null ? GameManager.Instance.RunTime / 60f : 0f;
            return RollPartBiased(minRarity, minutes);
        }

        public static TankPartData RollPartBiased(Rarity minRarity, float minutes)
        {
            var catalog = All;
            if (catalog.Count == 0) return null;

            int min = (int)minRarity;
            // Со временем сдвигаем веса в сторону редких: каждый тир получает бонус minutes*0.12
            float total = 0f;
            float[] adj = new float[RarityInfo.DropWeights.Length];
            for (int i = min; i < adj.Length; i++)
            {
                float bias = 1f + (i - min) * minutes * 0.14f; // редкие растут быстрее
                adj[i] = RarityInfo.DropWeights[i] * bias;
                total += adj[i];
            }

            int rarity = min;
            float r = Random.value * total;
            for (int i = min; i < adj.Length; i++)
            {
                r -= adj[i];
                if (r <= 0f) { rarity = i; break; }
            }

            var candidates = catalog.FindAll(p => (int)p.rarity == rarity);
            if (candidates.Count == 0) candidates = catalog.FindAll(p => (int)p.rarity >= min);
            if (candidates.Count == 0) candidates = catalog;
            return candidates[Random.Range(0, candidates.Count)];
        }
    }
}
