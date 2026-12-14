using System;
using System.Collections.Generic;
using UnityEngine;
using TankGame.Data;

namespace TankGame.Player
{
    /// <summary>
    /// Итоговые характеристики забега: база + детали танка + улучшения.
    /// Итог = (база + сумма плоских) * (1 + сумма процентов).
    /// </summary>
    public class RunStats
    {
        static readonly StatType[] AllStats = (StatType[])Enum.GetValues(typeof(StatType));

        readonly Dictionary<StatType, float> baseValues = new Dictionary<StatType, float>();
        readonly List<StatMod> partMods = new List<StatMod>();
        readonly List<UpgradeData> upgrades = new List<UpgradeData>();

        public Dictionary<StatType, float> Values { get; } = new Dictionary<StatType, float>();
        public event Action Changed;
        public int UpgradeStacks => upgrades.Count;

        public RunStats()
        {
            SetBase(StatType.MaxHp, 100f);
            SetBase(StatType.MoveSpeed, 3.5f);
            SetBase(StatType.Armor, 0f);
            SetBase(StatType.Regen, 0f);
            SetBase(StatType.Damage, 10f);
            SetBase(StatType.FireRate, 2f);
            SetBase(StatType.ProjectileSpeed, 11f);
            SetBase(StatType.Projectiles, 1f);
            SetBase(StatType.Pierce, 0f);
            SetBase(StatType.CritChance, 0.05f);
            SetBase(StatType.CritDamage, 0.5f);
            SetBase(StatType.XpGain, 1f);
            SetBase(StatType.MagnetRadius, 1.6f);
            SetBase(StatType.TurnSpeed, 300f);
            Rebuild();
        }

        void SetBase(StatType t, float v) => baseValues[t] = v;

        public float Get(StatType t) => Values.TryGetValue(t, out float v) ? v : 0f;
        public int GetInt(StatType t) => Mathf.RoundToInt(Get(t));

        /// <summary>Заменяет вклад деталей (вызывается при смене оборудования).</summary>
        public void SetParts(List<StatMod> hull, List<StatMod> turret, List<StatMod> barrel)
        {
            partMods.Clear();
            if (hull != null) partMods.AddRange(hull);
            if (turret != null) partMods.AddRange(turret);
            if (barrel != null) partMods.AddRange(barrel);
            Rebuild();
        }

        public void AddUpgrade(UpgradeData up)
        {
            upgrades.Add(up);
            Rebuild();
        }

        void Rebuild()
        {
            var flat = new Dictionary<StatType, float>();
            var percent = new Dictionary<StatType, float>();

            void Accumulate(IEnumerable<StatMod> mods)
            {
                foreach (var m in mods)
                {
                    var target = m.isPercent ? percent : flat;
                    target.TryGetValue(m.type, out float cur);
                    target[m.type] = cur + m.value;
                }
            }

            Accumulate(partMods);
            foreach (var u in upgrades) Accumulate(u.mods);

            foreach (var t in AllStats)
            {
                baseValues.TryGetValue(t, out float b);
                flat.TryGetValue(t, out float f);
                percent.TryGetValue(t, out float p);
                Values[t] = (b + f) * (1f + p);
            }
            Changed?.Invoke();
        }
    }
}
