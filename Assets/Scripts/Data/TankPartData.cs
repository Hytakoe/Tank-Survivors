using System.Collections.Generic;
using UnityEngine;
using TankGame.Core;

namespace TankGame.Data
{
    public enum PartType { Hull = 0, Turret = 1, Barrel = 2 }

    public static class PartTypeInfo
    {
        public static readonly string[] NamesRu = { "Основа", "Башня", "Пушка" };
        public static readonly string[] NamesEn = { "Hull", "Turret", "Barrel" };
        public static readonly string[] NamesTr = { "Gövde", "Kule", "Namlu" };

        public static string Name(PartType t)
        {
            var lang = LocalizationManager.Current;
            return lang switch
            {
                LocalizationManager.Lang.En => NamesEn[(int)t],
                LocalizationManager.Lang.Tr => NamesTr[(int)t],
                _ => NamesRu[(int)t],
            };
        }

        // Обратная совместимость
        public static string NameRu(PartType t) => NamesRu[(int)t];
    }

    /// <summary>Составная деталь танка: основа с гусеницами, башня или пушка.</summary>
    [CreateAssetMenu(menuName = "TankGame/Tank Part")]
    public class TankPartData : ScriptableObject
    {
        public PartType partType;
        public Rarity rarity = Rarity.Common;
        public string titleRu = "Деталь";
        public string titleEn = "";
        public string titleTr = "";
        [TextArea] public string descRu = "";
        public string descEn = "";
        public string descTr = "";
        public Color tint = Color.white;
        public string iconName = "part_icon"; // имя PNG в Assets/Resources/Art без расширения
        public List<StatMod> mods = new List<StatMod>();

        public string GetTitle()
        {
            var lang = LocalizationManager.Current;
            string s = lang switch
            {
                LocalizationManager.Lang.En => titleEn,
                LocalizationManager.Lang.Tr => titleTr,
                _ => titleRu,
            };
            return string.IsNullOrEmpty(s) ? titleRu : s;
        }

        public string GetDesc()
        {
            var lang = LocalizationManager.Current;
            string s = lang switch
            {
                LocalizationManager.Lang.En => descEn,
                LocalizationManager.Lang.Tr => descTr,
                _ => descRu,
            };
            return string.IsNullOrEmpty(s) ? descRu : s;
        }
    }

    /// <summary>Оценка «силы» набора модификаторов — чтобы решать, лучше ли новая деталь установленной.</summary>
    public static class PartScoring
    {
        static readonly Dictionary<StatType, float> FlatWeight = new Dictionary<StatType, float>
        {
            { StatType.MaxHp, 0.50f }, { StatType.MoveSpeed, 30f }, { StatType.Armor, 90f },
            { StatType.Regen, 4f }, { StatType.Damage, 2.5f }, { StatType.FireRate, 28f },
            { StatType.ProjectileSpeed, 5f }, { StatType.Projectiles, 34f }, { StatType.Pierce, 22f },
            { StatType.CritChance, 70f }, { StatType.CritDamage, 45f }, { StatType.XpGain, 25f },
            { StatType.MagnetRadius, 10f }, { StatType.TurnSpeed, 0.20f },
            { StatType.BlastRadius, 18f }
        };

        public static float Evaluate(List<StatMod> mods)
        {
            if (mods == null) return 0f;
            float score = 0f;
            foreach (var m in mods)
            {
                if (!FlatWeight.TryGetValue(m.type, out float w)) w = 1f;
                score += m.isPercent ? Mathf.Abs(m.value) * 100f * w * 0.35f
                                     : Mathf.Abs(m.value) * w;
            }
            return score;
        }
    }
}
