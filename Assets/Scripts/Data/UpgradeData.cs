using System.Collections.Generic;
using UnityEngine;
using TankGame.Core;

namespace TankGame.Data
{
    /// <summary>Улучшение на выбор при повышении уровня.</summary>
    [CreateAssetMenu(menuName = "TankGame/Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        public string id = "upgrade";
        public Rarity rarity = Rarity.Common;
        public string titleRu = "Улучшение";
        public string titleEn = "";
        public string titleTr = "";
        [TextArea] public string descRu = "";
        public string descEn = "";
        public string descTr = "";
        public int maxStacks = 5;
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
}
