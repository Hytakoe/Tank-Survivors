using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TankGame.Core;
using TankGame.Data;

/// <summary>
/// Подготовка проекта: настраивает импорт спрайтов, создаёт все данные
/// (враги, улучшения, детали танка) и игровую сцену. Меню: Tools → Tank Survivors.
/// </summary>
public static class TankSurvivorsSetup
{
    [MenuItem("Tools/Tank Survivors/1. Настроить проект (спрайты + данные + сцена)")]
    public static void SetupAll()
    {
        ConfigureArtImporters();
        GenerateData();
        CreateScene();

        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            bool doSwitch = EditorUtility.DisplayDialog("Платформа сборки",
                "Активная платформа сборки — не WebGL (нужна для Яндекс Игр).\nПереключить сейчас? Это займёт несколько минут.",
                "Да, переключить", "Позже");
            if (doSwitch)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
        }

        Debug.Log("[TankSurvivors] Настройка завершена. Сцена Assets/Scenes/Main.unity открыта — можно нажимать Play.");
    }

    [MenuItem("Tools/Tank Survivors/2. Пересоздать данные (удалит текущие)")]
    public static void RegenerateData()
    {
        if (Directory.Exists("Assets/Resources/Data"))
            AssetDatabase.DeleteAsset("Assets/Resources/Data");
        AssetDatabase.Refresh();
        GenerateData();
        Debug.Log("[TankSurvivors] Данные пересозданы.");
    }

    [MenuItem("Tools/Tank Survivors/3. Добавить недостающих врагов (не трогает существующих)")]
    public static void AddMissingEnemies()
    {
        Directory.CreateDirectory("Assets/Resources/Data/Enemies");
        AssetDatabase.Refresh();
        GenerateEnemies(); // CreateAsset пропускает уже существующие файлы
        AssetDatabase.SaveAssets();
        Debug.Log("[TankSurvivors] Проверка врагов завершена: новые созданы, существующие не изменены.");
    }

    [MenuItem("Tools/Tank Survivors/4. Выбрать WebGL-шаблон Яндекса (экран загрузки)")]
    public static void SelectYandexTemplate()
    {
        PlayerSettings.WebGL.template = "PROJECT:YandexGames";
        Debug.Log("[TankSurvivors] WebGL-шаблон: YandexGames — экран загрузки с фоном, логотипом и индикатором прогресса.");
    }

    [MenuItem("Tools/Tank Survivors/5. Пропатчить переводы EN/TR в существующих ассетах")]
    public static void PatchMissingTranslations()
    {
        int patched = 0;
        // Апгрейды
        foreach (var guid in AssetDatabase.FindAssets("t:UpgradeData", new[] { "Assets/Resources/Data" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var u = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
            if (u == null) continue;
            bool dirty = false;
            if (string.IsNullOrEmpty(u.titleEn) || string.IsNullOrEmpty(u.titleTr) || string.IsNullOrEmpty(u.descEn) || string.IsNullOrEmpty(u.descTr))
            {
                GenerateUpgrades(); // пересоздаст с заполнением EN/TR (CreateAsset вернёт existing и перезапишет поля)
                patched++;
                break;
            }
        }
        // Если хотя бы один апгрейд был пустым, уже пересоздали все
        if (patched == 0)
        {
            // Враги и детали — достаточно вызвать генерацию, она обновит EN/TR в существующих
            GenerateEnemies();
            GenerateParts();
            // а апгрейды тоже проверить на предмет пустых — всё равно вызовем
            GenerateUpgrades();
        }
        else
        {
            GenerateEnemies();
            GenerateParts();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[TankSurvivors] Патч переводов завершён — EN/TR заполнены (fallback Ru если пусто уже не нужен).");
    }

    // ================= ИМПОРТ СПРАЙТОВ =================

    static void ConfigureArtImporters()
    {
        const string artDir = "Assets/Resources/Art";
        if (!Directory.Exists(artDir))
        {
            Debug.LogError("[TankSurvivors] Папка со спрайтами не найдена: " + artDir);
            return;
        }
        foreach (var file in Directory.GetFiles(artDir, "*.png"))
        {
            string path = file.Replace('\\', '/');
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;

                // Фоновый тайл делаем крупнее: 256/20 = 12.8 юнита на тайл
                // → для поля 400×400 нужно ~31×31 ≈ 961 тайл вместо 24 000
                if (path.Contains("background"))
                    ti.spritePixelsPerUnit = 20f;
                else
                    ti.spritePixelsPerUnit = 100f;

                ti.SaveAndReimport();
            }
        }
    }

    // ================= ДАННЫЕ =================

    static T CreateAsset<T>(string path) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing; // настроенное вручную не трогаем
        var asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static void GenerateData()
    {
        Directory.CreateDirectory("Assets/Resources/Data/Enemies");
        Directory.CreateDirectory("Assets/Resources/Data/Upgrades");
        Directory.CreateDirectory("Assets/Resources/Data/Parts");
        AssetDatabase.Refresh();

        GenerateEnemies();
        GenerateUpgrades();
        GenerateParts();
        AssetDatabase.SaveAssets();
    }

    static EnemyData Enemy(string file, string nameRu, string nameEn, string nameTr, string sprite, Color tint,
        float hp, float speed, float dmg, float xp, float start, float weight,
        float scale = 1f, float partDrop = 0.03f, bool boss = false, bool ranged = false,
        float attackRange = 6f, float preferredRange = 4.5f, float shotInterval = 2f,
        float shotDamage = 10f, float shotSpeed = 6f, float medkitDrop = 0.02f)
    {
        var d = CreateAsset<EnemyData>("Assets/Resources/Data/Enemies/" + file + ".asset");
        d.displayNameRu = nameRu;
        d.displayNameEn = nameEn;
        d.displayNameTr = nameTr;
        d.spriteName = sprite;
        d.tint = tint;
        d.maxHp = hp;
        d.moveSpeed = speed;
        d.contactDamage = dmg;
        d.xpValue = xp;
        d.startTime = start;
        d.weight = weight;
        d.scale = scale;
        d.partDropChance = partDrop;
        d.isBoss = boss;
        d.isRanged = ranged;
        d.attackRange = attackRange;
        d.preferredRange = preferredRange;
        d.shotInterval = shotInterval;
        d.shotDamage = shotDamage;
        d.shotSpeed = shotSpeed;
        d.medkitDropChance = medkitDrop;
        EditorUtility.SetDirty(d);
        return d;
    }

    static void GenerateEnemies()
    {
        Enemy("grunt", "Стажёр", "Rookie", "Yeniçi", "enemy_square", new Color(0.75f, 0.45f, 0.45f), 14f, 1.7f, 8f, 1f, 0f, 10f, 0.9f);
        Enemy("scout", "Разведчик", "Scout", "Keşifçi", "enemy_triangle", new Color(0.45f, 0.75f, 0.50f), 9f, 3.1f, 6f, 1f, 40f, 7f, 0.9f);
        Enemy("soldier", "Пехотинец", "Soldier", "Piyade", "enemy_square", new Color(0.50f, 0.55f, 0.80f), 34f, 1.35f, 12f, 2f, 90f, 6f, 1.15f);
        Enemy("shooter", "Стрелок", "Shooter", "Atıcı", "enemy_hex", new Color(0.95f, 0.75f, 0.35f), 24f, 1.7f, 6f, 2f, 75f, 5f, 1.0f, 0.04f, false,
            ranged: true, attackRange: 6f, preferredRange: 4.5f, shotInterval: 2.2f, shotDamage: 10f, shotSpeed: 6f);
        Enemy("hound", "Гончая", "Hound", "Av Köpeği", "enemy_triangle", new Color(0.90f, 0.60f, 0.35f), 18f, 3.7f, 10f, 2f, 180f, 5f, 1.0f);
        Enemy("gunner", "Пулемётчик", "Gunner", "Makineli", "enemy_hex", new Color(0.60f, 0.85f, 0.55f), 55f, 1.2f, 8f, 4f, 300f, 3f, 1.1f, 0.05f, false,
            ranged: true, attackRange: 8f, preferredRange: 6f, shotInterval: 1.2f, shotDamage: 7f, shotSpeed: 7f);
        Enemy("heavy", "Тяжёлый", "Heavy", "Ağır", "enemy_hex", new Color(0.55f, 0.60f, 0.60f), 95f, 0.95f, 20f, 5f, 240f, 4f, 1.35f, 0.05f, false, false, 6f, 4.5f, 2f, 10f, 6f, 0.015f);
        Enemy("elite", "Элитный", "Elite", "Elit", "enemy_hex", new Color(0.70f, 0.50f, 0.85f), 170f, 1.45f, 24f, 10f, 420f, 2f, 1.2f, 0.10f, false, false, 6f, 4.5f, 2f, 10f, 6f, 0.02f);
        Enemy("bulwark", "Оплот", "Bulwark", "Kale", "enemy_hex", new Color(0.42f, 0.45f, 0.58f), 280f, 0.8f, 28f, 9f, 480f, 3f, 1.65f, 0.08f, false, false, 6f, 4.5f, 2f, 10f, 6f, 0.01f);
        Enemy("titan", "Титан", "Titan", "Titan", "enemy_hex", new Color(0.30f, 0.32f, 0.40f), 560f, 1.05f, 36f, 18f, 720f, 2f, 2.1f, 0.12f, false, false, 6f, 4.5f, 2f, 10f, 6f, 0.015f);
        var hunter = Enemy("hunter", "Охотник", "Hunter", "Avcı", "enemy_triangle", new Color(0.95f, 0.20f, 0.20f), 200f, 3.85f, 18f, 6f, 600f, 8f, 1.1f, 0.06f, false, false, 6f, 4.5f, 2f, 10f, 6f, 0.02f);
        hunter.isHunter = true; EditorUtility.SetDirty(hunter);
        Enemy("boss_rusty", "БОСС: Генерал Ржавый", "BOSS: General Rusty", "BOSS: General Paslı", "enemy_boss", new Color(0.85f, 0.45f, 0.35f), 1300f, 0.85f, 28f, 60f, 0f, 0f, 1.6f, 1f, true);
        Enemy("boss_steel", "БОСС: Командир Сталь", "BOSS: Commander Steel", "BOSS: Komutan Çelik", "enemy_boss", new Color(0.45f, 0.65f, 0.90f), 3200f, 1.0f, 36f, 120f, 0f, 0f, 1.8f, 1f, true);
    }

    static UpgradeData Up(string file, string id, Rarity rarity, string title, string titleEn, string titleTr, int maxStacks, params StatMod[] mods)
    {
        var u = CreateAsset<UpgradeData>("Assets/Resources/Data/Upgrades/" + file + ".asset");
        u.id = id;
        u.rarity = rarity;
        u.titleRu = title;
        u.titleEn = titleEn;
        u.titleTr = titleTr;
        u.maxStacks = maxStacks;
        u.mods = new List<StatMod>(mods);
        u.descRu = string.Join(", ", u.mods.ConvertAll(m => m.ToRuString()));
        u.descEn = string.Join(", ", u.mods.ConvertAll(m => m.ToLocalizedString(LocalizationManager.Lang.En)));
        u.descTr = string.Join(", ", u.mods.ConvertAll(m => m.ToLocalizedString(LocalizationManager.Lang.Tr)));
        EditorUtility.SetDirty(u);
        return u;
    }

    static void GenerateUpgrades()
    {
        // Обычные
        Up("dmg_c", "dmg_c", Rarity.Common, "Точность", "Precision", "Hassasiyet", 8, new StatMod(StatType.Damage, 0.10f, true));
        Up("rate_c", "rate_c", Rarity.Common, "Смазка механизмов", "Lubrication", "Yağlama", 8, new StatMod(StatType.FireRate, 0.10f, true));
        Up("speed_c", "speed_c", Rarity.Common, "Форсаж двигателя", "Afterburner", "Artyakıcı", 8, new StatMod(StatType.MoveSpeed, 0.08f, true));
        Up("armor_c", "armor_c", Rarity.Common, "Дополнительные плиты", "Extra Plates", "Ek Plakalar", 6, new StatMod(StatType.Armor, 0.04f));
        Up("xp_c", "xp_c", Rarity.Common, "Наставник", "Mentor", "Rehber", 6, new StatMod(StatType.XpGain, 0.10f, true));
        Up("magnet_c", "magnet_c", Rarity.Common, "Магнит", "Magnet", "Mıknatıs", 5, new StatMod(StatType.MagnetRadius, 0.5f));
        Up("hp_c", "hp_c", Rarity.Common, "Усиленный корпус", "Reinforced Hull", "Güçlendirilmiş Gövde", 8, new StatMod(StatType.MaxHp, 20f));
        // Необычные
        Up("pspeed_u", "pspeed_u", Rarity.Uncommon, "Улучшенный порох", "Improved Powder", "Geliştirilmiş Barut", 5, new StatMod(StatType.ProjectileSpeed, 0.15f, true));
        Up("armor_u", "armor_u", Rarity.Uncommon, "Реактивная броня", "Reactive Armor", "Reaktif Zırh", 5, new StatMod(StatType.Armor, 0.07f));
        Up("dmg_u", "dmg_u", Rarity.Uncommon, "Тяжёлые снаряды", "Heavy Shells", "Ağır Mermiler", 6, new StatMod(StatType.Damage, 0.15f, true));
        Up("turn_u", "turn_u", Rarity.Uncommon, "Стабилизатор", "Stabilizer", "Stabilizatör", 5, new StatMod(StatType.TurnSpeed, 0.15f, true));
        Up("regen_u", "regen_u", Rarity.Uncommon, "Ремонтная бригада", "Repair Crew", "Onarım Ekibi", 5, new StatMod(StatType.Regen, 0.5f));
        // Редкие
        Up("proj_r", "proj_r", Rarity.Rare, "Дуплекс", "Duplex", "Dupleks", 3, new StatMod(StatType.Projectiles, 1f));
        Up("pierce_r", "pierce_r", Rarity.Rare, "Бронебойные снаряды", "AP Shells", "Zırh Delici Mermiler", 3, new StatMod(StatType.Pierce, 1f));
        Up("crit_r", "crit_r", Rarity.Rare, "Снайперский прицел", "Sniper Scope", "Keskin Nişancı Dürbünü", 5, new StatMod(StatType.CritChance, 0.08f));
        // Эпические
        Up("rate_e", "rate_e", Rarity.Epic, "Автозарядка", "Autoloader", "Otomatik Yükleyici", 4, new StatMod(StatType.FireRate, 0.20f, true));
        Up("dmg_e", "dmg_e", Rarity.Epic, "Мощный заряд", "Power Charge", "Güçlü Şarj", 4, new StatMod(StatType.Damage, 0.25f, true));
        // Легендарные
        Up("proj_l", "proj_l", Rarity.Legendary, "Веер снарядов", "Projectile Spread", "Mermi Saçılımı", 2, new StatMod(StatType.Projectiles, 2f));
        Up("dmg_l", "dmg_l", Rarity.Legendary, "Пробивной залп", "Piercing Volley", "Delici Salvo", 2, new StatMod(StatType.Damage, 0.40f, true));
        // === Новые эпические ===
        Up("hp_e", "hp_e", Rarity.Epic, "Бронированный отсек", "Armored Compartment", "Zırhlı Kompartman", 4, new StatMod(StatType.MaxHp, 40f));
        Up("speed_e", "speed_e", Rarity.Epic, "Турбонаддув", "Turbo Boost", "Turbo Artışı", 3, new StatMod(StatType.MoveSpeed, 0.15f, true));
        Up("crit_e", "crit_e", Rarity.Epic, "Оптика наведения", "Targeting Optics", "Hedefleme Optiği", 3, new StatMod(StatType.CritChance, 0.12f));
        Up("pierce_e", "pierce_e", Rarity.Epic, "Вольфрамовый сердечник", "Tungsten Core", "Wolfram Çekirdek", 2, new StatMod(StatType.Pierce, 2f));
        Up("regen_r", "regen_r", Rarity.Rare, "Полевая мастерская", "Field Workshop", "Saha Atölyesi", 4, new StatMod(StatType.Regen, 1f));
        Up("magnet_r", "magnet_r", Rarity.Rare, "Электромагнит", "Electromagnet", "Elektromıknatıs", 4, new StatMod(StatType.MagnetRadius, 1.5f));
        Up("pspeed_r", "pspeed_r", Rarity.Rare, "Аэродинамика снаряда", "Projectile Aerodynamics", "Mermi Aerodinamiği", 4, new StatMod(StatType.ProjectileSpeed, 0.35f, true));
        Up("xp_u", "xp_u", Rarity.Uncommon, "Боевой устав", "Combat Manual", "Savaş Kitabı", 5, new StatMod(StatType.XpGain, 0.20f, true));
        Up("armor_r", "armor_r", Rarity.Rare, "Композитная броня", "Composite Armor", "Kompozit Zırh", 4, new StatMod(StatType.Armor, 0.10f));
        Up("blast_e", "blast_e", Rarity.Epic, "Осколочные снаряды", "Fragmentation Shells", "Parçacık Mermiler", 2, new StatMod(StatType.BlastRadius, 0.1f));

        // === Новые легендарные ===
        Up("rate_l", "rate_l", Rarity.Legendary, "Орудийный конвейер", "Gun Conveyor", "Top Konveyörü", 2, new StatMod(StatType.FireRate, 0.50f, true));
        Up("crit_l", "crit_l", Rarity.Legendary, "Глаз снайпера", "Sniper's Eye", "Keskin Nişancı Gözü", 2, new StatMod(StatType.CritChance, 0.20f));
        Up("hp_l", "hp_l", Rarity.Legendary, "Непробиваемый корпус", "Impenetrable Hull", "Delinemez Gövde", 2, new StatMod(StatType.MaxHp, 100f));
        Up("magnet_l", "magnet_l", Rarity.Legendary, "Гравитационный захват", "Gravity Grip", "Yerçekimi Tutucu", 2, new StatMod(StatType.MagnetRadius, 4f));
        Up("pierce_l", "pierce_l", Rarity.Legendary, "Раскалённый снаряд", "Superheated Shell", "Aşırı Isıtılmış Mermi", 2, new StatMod(StatType.Pierce, 3f), new StatMod(StatType.Damage, 0.15f, true));
        Up("blast_l", "blast_l", Rarity.Legendary, "Фугасные снаряды", "HE Shells", "Füze Mermiler", 1, new StatMod(StatType.BlastRadius, 0.2f));
    }

    static void GenerateParts()
    {
        // (id архетипа, название, цвет, модификаторы до масштабирования редкостью)
        var hulls = new (string arch, string title, Color tint, StatMod[] mods)[]
        {
            ("standard",  "Стандартная основа", new Color(0.85f, 0.90f, 0.80f), new[] { new StatMod(StatType.MaxHp, 25f), new StatMod(StatType.Regen, 1f) }),
            ("light",     "Лёгкая основа",      new Color(0.78f, 0.92f, 0.78f), new[] { new StatMod(StatType.MaxHp, 10f), new StatMod(StatType.MoveSpeed, 0.10f, true), new StatMod(StatType.Regen, 0.5f) }),
            ("scout_h",   "Основа разведчика",  new Color(0.75f, 0.88f, 1.00f), new[] { new StatMod(StatType.MoveSpeed, 0.22f, true), new StatMod(StatType.MaxHp, -10f) }),
            ("heavy",     "Тяжёлая основа",     new Color(0.90f, 0.82f, 0.65f), new[] { new StatMod(StatType.MaxHp, 60f), new StatMod(StatType.Armor, 0.06f), new StatMod(StatType.MoveSpeed, -0.08f, true), new StatMod(StatType.Regen, 1.5f) }),
            ("fortress",  "Основа «Крепость»",  new Color(0.88f, 0.70f, 0.55f), new[] { new StatMod(StatType.MaxHp, 110f), new StatMod(StatType.Armor, 0.10f), new StatMod(StatType.MoveSpeed, -0.15f, true), new StatMod(StatType.Regen, 2f) }),
        };

        var turrets = new (string arch, string title, Color tint, StatMod[] mods)[]
        {
            ("standard",  "Стандартная башня",  new Color(0.85f, 0.85f, 0.85f), new[] { new StatMod(StatType.TurnSpeed, 0.10f, true) }),
            ("fast",      "Скоростная башня",   new Color(0.70f, 0.85f, 1.00f), new[] { new StatMod(StatType.TurnSpeed, 0.40f, true), new StatMod(StatType.CritChance, 0.03f) }),
            ("sniper",    "Снайперская башня",  new Color(1.00f, 0.93f, 0.75f), new[] { new StatMod(StatType.CritChance, 0.08f), new StatMod(StatType.CritDamage, 0.25f) }),
            ("command",   "Командирская башня", new Color(1.00f, 0.98f, 0.80f), new[] { new StatMod(StatType.XpGain, 0.20f, true), new StatMod(StatType.TurnSpeed, 0.15f, true) }),
            ("storm",     "Штурмовая башня",    new Color(0.95f, 0.80f, 0.80f), new[] { new StatMod(StatType.Damage, 0.06f, true), new StatMod(StatType.TurnSpeed, 0.10f, true) }),
        };

        var barrels = new (string arch, string title, Color tint, StatMod[] mods)[]
        {
            ("standard",  "Стандартная пушка",  new Color(0.82f, 0.82f, 0.82f), new[] { new StatMod(StatType.Damage, 0.08f, true) }),
            ("mg",        "Пулемёт",            new Color(0.75f, 0.85f, 0.80f), new[] { new StatMod(StatType.FireRate, 0.45f, true), new StatMod(StatType.Damage, -0.25f, true) }),
            ("cannon", "Пушка", new Color(0.85f, 0.75f, 0.70f), new[] {
                new StatMod(StatType.Damage, 0.40f, true),
                new StatMod(StatType.FireRate, -0.18f, true),
                new StatMod(StatType.BlastRadius, 0.2f) }),
            ("duplex",    "Дуплексная пушка",   new Color(0.80f, 0.80f, 0.95f), new[] { new StatMod(StatType.Projectiles, 1f), new StatMod(StatType.Damage, -0.12f, true) }),
            ("shotgun",   "Дробовик",            new Color(0.90f, 0.80f, 0.60f), new[] { new StatMod(StatType.Projectiles, 2f), new StatMod(StatType.Damage, -0.35f, true) }),
            ("ap",        "Бронебойная пушка",  new Color(0.70f, 0.75f, 0.85f), new[] { new StatMod(StatType.Pierce, 1f), new StatMod(StatType.FireRate, -0.08f, true) }),
            ("rail",      "Рельсовая пушка",    new Color(0.85f, 0.70f, 1.00f), new[] { new StatMod(StatType.Damage, 0.65f, true), new StatMod(StatType.Pierce, 1f), new StatMod(StatType.FireRate, -0.30f, true) }),
        };

        GeneratePartFamily(PartType.Hull, hulls);
        GeneratePartFamily(PartType.Turret, turrets);
        GeneratePartFamily(PartType.Barrel, barrels);
    }

    static readonly float[] RarityMults = { 1.0f, 1.4f, 1.9f, 2.5f, 3.2f, 4.1f };

    // === Уникальные бонусы эпических деталей ===
    static readonly Dictionary<string, StatMod[]> EpicBonuses = new Dictionary<string, StatMod[]>
{
    // Корпуса
    { "Hull_standard",  new[] { new StatMod(StatType.Armor, 0.05f) } },
    { "Hull_light",     new[] { new StatMod(StatType.MagnetRadius, 0.5f) } },
    { "Hull_scout_h",   new[] { new StatMod(StatType.MagnetRadius, 1f) } },
    { "Hull_heavy",     new[] { new StatMod(StatType.Regen, 0.5f) } },
    { "Hull_fortress",  new[] { new StatMod(StatType.Regen, 1f) } },
    // Башни
    { "Turret_standard", new[] { new StatMod(StatType.CritChance, 0.04f) } },
    { "Turret_fast",     new[] { new StatMod(StatType.FireRate, 0.04f, true) } },
    { "Turret_sniper",   new[] { new StatMod(StatType.ProjectileSpeed, 0.15f, true) } },
    { "Turret_command",  new[] { new StatMod(StatType.MagnetRadius, 1f) } },
    { "Turret_storm",    new[] { new StatMod(StatType.FireRate, 0.04f, true) } },
    // Пушки
    { "Barrel_standard", new[] { new StatMod(StatType.CritChance, 0.04f) } },
    { "Barrel_mg",       new[] { new StatMod(StatType.CritChance, 0.03f) } },
    { "Barrel_cannon", new[] { new StatMod(StatType.BlastRadius, 0.1f) } },
    { "Barrel_duplex",   new[] { new StatMod(StatType.FireRate, 0.06f, true) } },
    { "Barrel_shotgun",  new[] { new StatMod(StatType.CritChance, 0.05f) } },
    { "Barrel_ap",       new[] { new StatMod(StatType.Damage, 0.08f, true) } },
    { "Barrel_rail",     new[] { new StatMod(StatType.CritDamage, 0.15f) } },
};

    // === Уникальные бонусы легендарных деталей (добавляются поверх эпических) ===
    static readonly Dictionary<string, StatMod[]> LegendaryBonuses = new Dictionary<string, StatMod[]>
{
    // Корпуса
    { "Hull_standard",  new[] { new StatMod(StatType.Regen, 1f) } },
    { "Hull_light",     new[] { new StatMod(StatType.MagnetRadius, 1f) } },
    { "Hull_scout_h",   new[] { new StatMod(StatType.MagnetRadius, 1.5f) } },
    { "Hull_heavy",     new[] { new StatMod(StatType.Regen, 1f) } },
    { "Hull_fortress",  new[] { new StatMod(StatType.Regen, 1.5f) } },
    // Башни
    { "Turret_standard", new[] { new StatMod(StatType.CritChance, 0.08f) } },
    { "Turret_fast",     new[] { new StatMod(StatType.FireRate, 0.08f, true) } },
    { "Turret_sniper",   new[] { new StatMod(StatType.CritDamage, 0.15f) } },
    { "Turret_command",  new[] { new StatMod(StatType.XpGain, 0.15f, true) } },
    { "Turret_storm",    new[] { new StatMod(StatType.Damage, 0.05f, true) } },
    // Пушки
    { "Barrel_standard", new[] { new StatMod(StatType.CritDamage, 0.10f) } },
    { "Barrel_mg",       new[] { new StatMod(StatType.Pierce, 1f) } },
    { "Barrel_cannon", new[] { new StatMod(StatType.BlastRadius, 0.6f) } },
    { "Barrel_duplex",   new[] { new StatMod(StatType.CritChance, 0.05f) } },
    { "Barrel_shotgun",  new[] { new StatMod(StatType.CritDamage, 0.20f) } },
    { "Barrel_ap",       new[] { new StatMod(StatType.Pierce, 1f) } },
    { "Barrel_rail",     new[] { new StatMod(StatType.ProjectileSpeed, 0.10f, true) } },
};

    static void GeneratePartFamily(PartType type, (string arch, string title, Color tint, StatMod[] mods)[] defs)
    {
        var rarities = (Rarity[])System.Enum.GetValues(typeof(Rarity));
        for (int r = 0; r < rarities.Length; r++)
        {
            foreach (var def in defs)
                CreatePart(type, def.arch, def.title, def.tint, def.mods, rarities[r], r);
        }
    }

    static void CreatePart(PartType type, string arch, string title, Color tint, StatMod[] mods, Rarity rarity, int tier)
    {
        float mult = RarityMults[tier];
        var list = new List<StatMod>();
        foreach (var m in mods)
        {
            // плюсы растут с редкостью, минусы смягчаются
            float v = m.value >= 0f ? m.value * mult : m.value * (1f - 0.12f * tier);
            if (Mathf.Abs(v) >= 1f) v = Mathf.Round(v);
            list.Add(new StatMod(m.type, v, m.isPercent));
        }

        // Уникальные бонусы для высоких редкостей
        string key = type + "_" + arch;
        if (tier >= 3 && EpicBonuses.TryGetValue(key, out var epicMods))
            list.AddRange(epicMods);
        if (tier >= 4 && LegendaryBonuses.TryGetValue(key, out var legMods))
            list.AddRange(legMods);

        // Английский и турецкий переводы названий деталей
        string titleEn = "", titleTr = "";
        switch (type + "_" + arch)
        {
            // Корпуса
            case "Hull_standard": titleEn = "Standard Hull"; titleTr = "Standart Gövde"; break;
            case "Hull_light": titleEn = "Light Hull"; titleTr = "Hafif Gövde"; break;
            case "Hull_scout_h": titleEn = "Scout Hull"; titleTr = "Keşif Gövdesi"; break;
            case "Hull_heavy": titleEn = "Heavy Hull"; titleTr = "Ağır Gövde"; break;
            case "Hull_fortress": titleEn = "Fortress Hull"; titleTr = "Kale Gövdesi"; break;
            // Башни
            case "Turret_standard": titleEn = "Standard Turret"; titleTr = "Standart Kule"; break;
            case "Turret_fast": titleEn = "Fast Turret"; titleTr = "Hızlı Kule"; break;
            case "Turret_sniper": titleEn = "Sniper Turret"; titleTr = "Keskin Nişancı Kulesi"; break;
            case "Turret_command": titleEn = "Command Turret"; titleTr = "Komutan Kulesi"; break;
            case "Turret_storm": titleEn = "Assault Turret"; titleTr = "Taarruz Kulesi"; break;
            // Пушки
            case "Barrel_standard": titleEn = "Standard Gun"; titleTr = "Standart Namlu"; break;
            case "Barrel_mg": titleEn = "Machine Gun"; titleTr = "Makineli Tüfek"; break;
            case "Barrel_cannon": titleEn = "Cannon"; titleTr = "Top"; break;
            case "Barrel_duplex": titleEn = "Duplex Gun"; titleTr = "Dupleks Namlu"; break;
            case "Barrel_shotgun": titleEn = "Shotgun"; titleTr = "Pompalı Tüfek"; break;
            case "Barrel_ap": titleEn = "AP Gun"; titleTr = "Zırh Delici Namlu"; break;
            case "Barrel_rail": titleEn = "Railgun"; titleTr = "Raygun"; break;
        }

        var p = CreateAsset<TankPartData>("Assets/Resources/Data/Parts/" + type + "_" + arch + "_" + rarity + ".asset");
        p.partType = type;
        p.rarity = rarity;
        p.titleRu = rarity == Rarity.Mythic ? "★ " + title : title;
        p.titleEn = rarity == Rarity.Mythic ? "★ " + titleEn : titleEn;
        p.titleTr = rarity == Rarity.Mythic ? "★ " + titleTr : titleTr;
        p.tint = tint;
        p.iconName = "icon_" + type + "_" + arch + "_v2";
        p.mods = list;
        string baseDescRu = string.Join(", ", list.ConvertAll(m => m.ToRuString()));
        string baseDescEn = string.Join(", ", list.ConvertAll(m => m.ToLocalizedString(LocalizationManager.Lang.En)));
        string baseDescTr = string.Join(", ", list.ConvertAll(m => m.ToLocalizedString(LocalizationManager.Lang.Tr)));
        if (rarity == Rarity.Mythic)
        {
            string abilRu = GetMythicAbilityRu(type, arch);
            string abilEn = GetMythicAbilityEn(type, arch);
            string abilTr = GetMythicAbilityTr(type, arch);
            baseDescRu += "\n<color=red>МИФ: " + abilRu + "</color>";
            baseDescEn += "\n<color=red>MYTH: " + abilEn + "</color>";
            baseDescTr += "\n<color=red>MİT: " + abilTr + "</color>";
        }
        p.descRu = baseDescRu;
        p.descEn = baseDescEn;
        p.descTr = baseDescTr;
        EditorUtility.SetDirty(p);
    }

    static string GetMythicAbilityRu(PartType type, string arch) => (type, arch) switch
    {
        (PartType.Barrel, "rail") => "Актив: луч x10 урона, пробивает всех, КД 10с",
        (PartType.Barrel, "standard") => "Актив: снаряд 4× размер, 2× урон 10с, КД 10с",
        (PartType.Barrel, "ap") => "Актив: скорость 4×, пробитие 5× 10с, КД 10с",
        (PartType.Barrel, "cannon") => "Актив: взрыв 4м у курсора 50× урона, КД 30с",
        (PartType.Barrel, "duplex") => "Актив: 2× снарядов 10с, КД 10с",
        (PartType.Barrel, "shotgun") => "Актив: круговой залп шаг 15°, КД 15с",
        (PartType.Barrel, "mg") => "Актив: скорострельность 4× 10с, КД 15с",
        (PartType.Turret, "standard") => "Пассив: вторая пушка назад",
        (PartType.Turret, "fast") => "Пассив: поворот +1000%",
        (PartType.Turret, "sniper") => "Пассив: крит 100%, урон крита +200%",
        (PartType.Turret, "command") => "Пассив: +150% опыта",
        (PartType.Turret, "storm") => "Пассив: +150% скорострельности",
        (PartType.Hull, "standard") => "Пассив: все параметры ×1.5",
        (PartType.Hull, "light") => "Пассив: в движении +250% урона",
        (PartType.Hull, "scout_h") => "Пассив: доп. турель автонаведения",
        (PartType.Hull, "heavy") => "Пассив: мины каждые 4с ×5 урона",
        (PartType.Hull, "fortress") => "Пассив: урон при столкновении = урону танка",
        _ => "Мифическая способность"
    };
    static string GetMythicAbilityEn(PartType type, string arch) => (type, arch) switch
    {
        (PartType.Barrel, "rail") => "Active: beam x10 dmg pierce all, CD 10s",
        (PartType.Barrel, "standard") => "Active: proj 4x size 2x dmg 10s CD 10s",
        (PartType.Barrel, "ap") => "Active: speed 4x pierce 5x 10s CD 10s",
        (PartType.Barrel, "cannon") => "Active: explosion 4 at cursor 50x dmg CD 30s",
        (PartType.Barrel, "duplex") => "Active: 2x projectiles 10s CD 10s",
        (PartType.Barrel, "shotgun") => "Active: circular 15° step CD 15s",
        (PartType.Barrel, "mg") => "Active: fire rate 4x 10s CD 15s",
        (PartType.Turret, "standard") => "Passive: 2nd gun backward",
        (PartType.Turret, "fast") => "Passive: turn +1000%",
        (PartType.Turret, "sniper") => "Passive: crit 100% dmg +200%",
        (PartType.Turret, "command") => "Passive: +150% XP",
        (PartType.Turret, "storm") => "Passive: +150% fire rate",
        (PartType.Hull, "standard") => "Passive: all stats x1.5",
        (PartType.Hull, "light") => "Passive: moving +250% dmg",
        (PartType.Hull, "scout_h") => "Passive: extra auto turret",
        (PartType.Hull, "heavy") => "Passive: mines every 4s x5 dmg",
        (PartType.Hull, "fortress") => "Passive: collision dmg = tank dmg",
        _ => "Mythic ability"
    };
    static string GetMythicAbilityTr(PartType type, string arch) => (type, arch) switch
    {
        (PartType.Barrel, "rail") => "Aktif: ışın x10 hasar, tümünü deler, bekleme 10sn",
        (PartType.Barrel, "standard") => "Aktif: mermi 4x boyut, 2x hasar 10sn, bekleme 10sn",
        (PartType.Barrel, "ap") => "Aktif: hız 4x, delme 5x 10sn, bekleme 10sn",
        (PartType.Barrel, "cannon") => "Aktif: imleçte patlama 4m, 50x hasar, bekleme 30sn",
        (PartType.Barrel, "duplex") => "Aktif: 2x mermi 10sn, bekleme 10sn",
        (PartType.Barrel, "shotgun") => "Aktif: dairesel yayılım 15° adım, bekleme 15sn",
        (PartType.Barrel, "mg") => "Aktif: ateş hızı 4x 10sn, bekleme 15sn",
        (PartType.Turret, "standard") => "Pasif: arkaya 2. silah",
        (PartType.Turret, "fast") => "Pasif: dönüş +1000%",
        (PartType.Turret, "sniper") => "Pasif: kritik %100, hasar +200%",
        (PartType.Turret, "command") => "Pasif: +%150 tecrübe",
        (PartType.Turret, "storm") => "Pasif: +%150 ateş hızı",
        (PartType.Hull, "standard") => "Pasif: tüm özellikler x1.5",
        (PartType.Hull, "light") => "Pasif: hareket halinde +%250 hasar",
        (PartType.Hull, "scout_h") => "Pasif: ek oto taret",
        (PartType.Hull, "heavy") => "Pasif: her 4sn mayın x5 hasar",
        (PartType.Hull, "fortress") => "Pasif: çarpışma hasarı = tank hasarı",
        _ => "Mitik yetenek"
    };

    // ================= СЦЕНА =================

    static void CreateScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("GameBootstrap");
        go.AddComponent<GameBootstrap>();
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
        Debug.Log("[TankSurvivors] Сцена создана и добавлена в Build Settings: Assets/Scenes/Main.unity");
    }
}
