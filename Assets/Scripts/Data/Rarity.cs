using UnityEngine;
using TankGame.Core;

namespace TankGame.Data
{
    public enum Rarity { Common = 0, Uncommon = 1, Rare = 2, Epic = 3, Legendary = 4, Mythic = 5 }

    /// <summary>Цвета, названия и веса выпадения для редкостей.</summary>
    public static class RarityInfo
    {
        public static readonly Color[] Colors =
        {
            new Color(0.78f, 0.78f, 0.78f), // Обычный — серый
            new Color(0.40f, 0.85f, 0.40f), // Необычный — зелёный
            new Color(0.35f, 0.60f, 1.00f), // Редкий — синий
            new Color(0.85f, 0.45f, 1.00f), // Эпический — фиолетовый
            new Color(1.00f, 0.65f, 0.20f), // Легендарный — оранжевый
            new Color(1.00f, 0.20f, 0.20f)  // Мифический — красный
        };

        public static readonly string[] NamesRu =
            { "Обычный", "Необычный", "Редкий", "Эпический", "Легендарный", "Мифический" };

        public static readonly string[] NamesEn =
            { "Common", "Uncommon", "Rare", "Epic", "Legendary", "Mythic" };

        public static readonly string[] NamesTr =
            { "Standart", "Olağandışı", "Nadir", "Epik", "Efsanevi", "Mitik" };

        // Шансы при выпадении детали (сумма = 100+)
        public static readonly float[] DropWeights = { 40f, 30f, 18f, 9f, 3f, 0.6f };

        public static Color ColorOf(Rarity r) => Colors[(int)r];

        public static string Name(Rarity r)
        {
            var lang = LocalizationManager.Current;
            return lang switch
            {
                LocalizationManager.Lang.En => NamesEn[(int)r],
                LocalizationManager.Lang.Tr => NamesTr[(int)r],
                _ => NamesRu[(int)r],
            };
        }

        // Обратная совместимость
        public static string NameRu(Rarity r) => NamesRu[(int)r];
    }
}
