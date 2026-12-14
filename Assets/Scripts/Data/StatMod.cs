using System;
using UnityEngine;
using TankGame.Core;

namespace TankGame.Data
{
    /// <summary>Один модификатор характеристики: плоский (+25 HP) или процентный (+10% урона).</summary>
    [Serializable]
    public class StatMod
    {
        public StatType type;
        public float value;
        public bool isPercent;

        public StatMod() { }

        public StatMod(StatType type, float value, bool isPercent = false)
        {
            this.type = type;
            this.value = value;
            this.isPercent = isPercent;
        }

        public string ToRuString()
        {
            return ToLocalizedString(LocalizationManager.Lang.Ru);
        }

        public string ToLocalizedString(LocalizationManager.Lang lang = LocalizationManager.Lang.Ru)
        {
            // Броня, крит и множители всегда показываем в процентах
            bool asPercent = isPercent
                || type == StatType.Armor
                || type == StatType.CritChance
                || type == StatType.CritDamage
                || type == StatType.XpGain;

            float shown = asPercent ? value * 100f : value;
            string sign = value >= 0f ? "+" : "-";
            string num = Mathf.Abs(shown).ToString("0.##");
            
            string statName = lang switch
            {
                LocalizationManager.Lang.En => StatNamesEn.Get(type),
                LocalizationManager.Lang.Tr => StatNamesTr.Get(type),
                _ => StatNamesRu.Get(type),
            };
            
            return sign + num + (asPercent ? "%" : "") + " " + statName;
        }

        public string ToLocalizedString()
        {
            return ToLocalizedString(LocalizationManager.Current);
        }
    }
}
