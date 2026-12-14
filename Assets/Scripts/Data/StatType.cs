namespace TankGame.Data
{
    public enum StatType
    {
        MaxHp,          // прочность, ед.
        MoveSpeed,      // юнитов/сек
        Armor,          // доля поглощения урона 0..0.8
        Regen,          // HP/сек
        Damage,         // урон снаряда
        FireRate,       // выстрелов/сек
        ProjectileSpeed,// юнитов/сек
        Projectiles,    // снарядов за выстрел
        Pierce,         // доп. цели после первого попадания
        CritChance,     // доля 0..1
        CritDamage,     // бонус урона при крите (крит = урон * (1 + значение))
        XpGain,         // множитель получаемого опыта
        MagnetRadius,   // радиус сбора кристаллов
        TurnSpeed,      // скорость поворота башни, град/сек
        BlastRadius     // радиус взрыва (урон по площади), юниты       
    }

    public static class StatNamesRu
    {
        public static string Get(StatType t)
        {
            switch (t)
            {
                case StatType.MaxHp: return "прочность";
                case StatType.MoveSpeed: return "скорость";
                case StatType.Armor: return "броня";
                case StatType.Regen: return "регенерация";
                case StatType.Damage: return "урон";
                case StatType.FireRate: return "скорострельность";
                case StatType.ProjectileSpeed: return "скорость снаряда";
                case StatType.Projectiles: return "снарядов";
                case StatType.Pierce: return "пробитие";
                case StatType.CritChance: return "шанс крита";
                case StatType.CritDamage: return "урон крита";
                case StatType.XpGain: return "опыт";
                case StatType.MagnetRadius: return "радиус сбора";
                case StatType.TurnSpeed: return "скорость башни";
                case StatType.BlastRadius: return "радиус взрыва";
                default: return t.ToString();
            }
        }
    }

    public static class StatNamesEn
    {
        public static string Get(StatType t)
        {
            switch (t)
            {
                case StatType.MaxHp: return "HP";
                case StatType.MoveSpeed: return "Speed";
                case StatType.Armor: return "Armor";
                case StatType.Regen: return "Regen";
                case StatType.Damage: return "Damage";
                case StatType.FireRate: return "Fire Rate";
                case StatType.ProjectileSpeed: return "Proj Speed";
                case StatType.Projectiles: return "Projectiles";
                case StatType.Pierce: return "Pierce";
                case StatType.CritChance: return "Crit Chance";
                case StatType.CritDamage: return "Crit Damage";
                case StatType.XpGain: return "XP Gain";
                case StatType.MagnetRadius: return "Magnet Radius";
                case StatType.TurnSpeed: return "Turret Speed";
                case StatType.BlastRadius: return "Blast Radius";
                default: return t.ToString();
            }
        }
    }

    public static class StatNamesTr
    {
        public static string Get(StatType t)
        {
            switch (t)
            {
                case StatType.MaxHp: return "Can";
                case StatType.MoveSpeed: return "Hız";
                case StatType.Armor: return "Zırh";
                case StatType.Regen: return "Yenilenme";
                case StatType.Damage: return "Hasar";
                case StatType.FireRate: return "Atış Hızı";
                case StatType.ProjectileSpeed: return "Mermi Hızı";
                case StatType.Projectiles: return "Mermi";
                case StatType.Pierce: return "Delme";
                case StatType.CritChance: return "Krit Şans";
                case StatType.CritDamage: return "Krit Hasar";
                case StatType.XpGain: return "XP Kazanımı";
                case StatType.MagnetRadius: return "Mıknatıs Yarıçapı";
                case StatType.TurnSpeed: return "Kule Hızı";
                case StatType.BlastRadius: return "Patlama Yarıçapı";
                default: return t.ToString();
            }
        }
    }
}
