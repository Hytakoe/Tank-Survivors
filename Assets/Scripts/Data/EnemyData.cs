using UnityEngine;
using TankGame.Core;

namespace TankGame.Data
{
    [CreateAssetMenu(menuName = "TankGame/Enemy")]
    public class EnemyData : ScriptableObject
    {
        [Header("Идентификация")]
        public string displayNameRu = "Враг";
        public string displayNameEn = "";
        public string displayNameTr = "";
        public string spriteName = "enemy_square"; // имя спрайта в Resources/Art
        public Color tint = Color.white;
        public float scale = 1f;

        [Header("Боевые параметры")]
        public float maxHp = 20f;
        public float moveSpeed = 1.6f;
        public float contactDamage = 8f;
        public float contactCooldown = 0.6f;
        public float xpValue = 1f;

        [Header("Дальний бой (для стрелков)")]
        public bool isRanged;                 // держит дистанцию и стреляет
        public float attackRange = 6f;        // с этой дистанции начинает стрелять
        public float preferredRange = 4.5f;   // ближе этого — отходит
        public float shotInterval = 2f;       // секунды между выстрелами
        public float shotDamage = 10f;
        public float shotSpeed = 6f;

        [Header("Дроп деталей")]
        [Range(0f, 1f)] public float partDropChance = 0.03f;
        [Range(0f, 1f)] public float medkitDropChance = 0.02f;

        [Header("Особый режим")]
        public bool isHunter = false; // если true — скорость = 1.1 * скорость игрока, HP как задано (200)

        [Header("Расписание спавна")]
        public float startTime = 0f; // с какой секунды забега появляется
        public float weight = 10f;   // вес при выборе
        public bool isBoss;

        public string GetDisplayName()
        {
            var lang = LocalizationManager.Current;
            string s = lang switch
            {
                LocalizationManager.Lang.En => displayNameEn,
                LocalizationManager.Lang.Tr => displayNameTr,
                _ => displayNameRu,
            };
            return string.IsNullOrEmpty(s) ? displayNameRu : s;
        }
    }
}
