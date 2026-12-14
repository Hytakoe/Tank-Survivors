using System.Collections.Generic;
using UnityEngine;
using YG;

namespace TankGame.Core
{
    /// <summary>
    /// Менеджер локализации: ru (основной), en, tr (резервные).
    /// Автоопределение через YG2.envir.lang / YG2.lang.
    /// Ручное переключение сохраняется в облако (YG2.saves) и PlayerPrefs.
    /// </summary>
    public static class LocalizationManager
    {
        public enum Lang { Ru, En, Tr }

        static readonly Lang[] Order = { Lang.Ru, Lang.En, Lang.Tr };
        static readonly string[] Codes = { "ru", "en", "tr" };
        static readonly string[] NativeNames = { "Русский", "English", "Türkçe" };

        public static Lang Current { get; private set; } = Lang.Ru;

        const string SaveKey = "lang";
        const string UserChoiceKey = "lang_user";

        public static void Init()
        {
            // 2.14 Автоопределение: SDK имеет приоритет на первом запуске и при тестах через debug-панель (SDK mocks).
            // Если пользователь ранее вручную выбирал язык (флаг lang_user), уважаем его облачное сохранение даже при смене SDK.
            string sdkLang = "";
            if (YG2.envir != null && !string.IsNullOrEmpty(YG2.envir.language)) sdkLang = YG2.envir.language;
            else if (!string.IsNullOrEmpty(YG2.lang)) sdkLang = YG2.lang;
            Lang fromSdk = Lang.Ru;
            bool hasSdk = false;
            if (!string.IsNullOrEmpty(sdkLang)) hasSdk = TryParse(sdkLang, out fromSdk);

            bool hasUserChoice = PlayerPrefs.HasKey(UserChoiceKey);
            if (hasUserChoice)
            {
                // Ручной выбор — приоритет сохранениям
                if (YG2.saves != null && !string.IsNullOrEmpty(YG2.saves.lang) && TryParse(YG2.saves.lang, out var fromCloudUser))
                {
                    Current = fromCloudUser;
                    return;
                }
                if (PlayerPrefs.HasKey(SaveKey) && TryParse(PlayerPrefs.GetString(SaveKey), out var fromPrefsUser))
                {
                    Current = fromPrefsUser;
                    return;
                }
            }

            // Нет ручного выбора — используем SDK (требование 2.14, индикатор I18N is used на старте)
            if (hasSdk)
            {
                Current = fromSdk;
                return;
            }

            // Fallback: облако / локально / Ru (на случай если SDK ещё не инициализирован — например редактор)
            if (YG2.saves != null && !string.IsNullOrEmpty(YG2.saves.lang) && TryParse(YG2.saves.lang, out var fromCloud))
            {
                Current = fromCloud;
                return;
            }
            if (PlayerPrefs.HasKey(SaveKey) && TryParse(PlayerPrefs.GetString(SaveKey), out var fromPrefs))
            {
                Current = fromPrefs;
                return;
            }
            Current = Lang.Ru;
        }

        static bool TryParse(string code, out Lang lang)
        {
            for (int i = 0; i < Codes.Length; i++)
                if (code.StartsWith(Codes[i], System.StringComparison.OrdinalIgnoreCase))
                {
                    lang = Order[i];
                    return true;
                }
            lang = Lang.Ru;
            return false;
        }

        public static void SetLanguage(Lang lang)
        {
            Current = lang;
            Save();
        }

        public static void SetLanguageByCode(string code)
        {
            if (TryParse(code, out var lang)) SetLanguage(lang);
        }

        public static void CycleLanguage()
        {
            int idx = System.Array.IndexOf(Order, Current);
            idx = (idx + 1) % Order.Length;
            SetLanguage(Order[idx]);
        }

        static void Save()
        {
            string code = Codes[(int)Current];
            if (YG2.saves != null)
            {
                YG2.saves.lang = code;
                YG2.SaveProgress();
            }
            PlayerPrefs.SetString(SaveKey, code);
            PlayerPrefs.SetString(UserChoiceKey, "1");
        }

        public static string GetCode() => Codes[(int)Current];
        public static string GetNativeName() => NativeNames[(int)Current];

        // ==================== ТЕКСТЫ ====================
        // Ключи соответствуют строкам в UIController

        static readonly Dictionary<string, Dictionary<Lang, string>> Table = new Dictionary<string, Dictionary<Lang, string>>
        {
            // HUD / общие
            { "kills_score", new() { { Lang.Ru, "Уничтожено: {0}   Счёт: {1}" }, { Lang.En, "Destroyed: {0}   Score: {1}" }, { Lang.Tr, "İmha: {0}   Puan: {1}" } } },
            { "kills_label", new() { { Lang.Ru, "Уничтожено:" }, { Lang.En, "Destroyed:" }, { Lang.Tr, "İmha:" } } },
            { "score_label", new() { { Lang.Ru, "Счёт:" }, { Lang.En, "Score:" }, { Lang.Tr, "Puan:" } } },
            { "score_sep_short", new() { { Lang.Ru, "  " }, { Lang.En, "  " }, { Lang.Tr, "  " } } },
            { "level", new() { { Lang.Ru, "Уровень {0}" }, { Lang.En, "Level {0}" }, { Lang.Tr, "Seviye {0}" } } },
            { "level_label", new() { { Lang.Ru, "Уровень:" }, { Lang.En, "Level:" }, { Lang.Tr, "Seviye:" } } },
            { "hp_format", new() { { Lang.Ru, "{0} / {1}" }, { Lang.En, "{0} / {1}" }, { Lang.Tr, "{0} / {1}" } } },
            { "time_format", new() { { Lang.Ru, "{0:00}:{1:00}" }, { Lang.En, "{0:00}:{1:00}" }, { Lang.Tr, "{0:00}:{1:00}" } } },
            { "boss_generic", new() { { Lang.Ru, "БОСС" }, { Lang.En, "BOSS" }, { Lang.Tr, "BOSS" } } },

            // Редкости
            { "rarity_Common", new() { { Lang.Ru, "Обычный" }, { Lang.En, "Common" }, { Lang.Tr, "Standart" } } },
            { "rarity_Uncommon", new() { { Lang.Ru, "Необычный" }, { Lang.En, "Uncommon" }, { Lang.Tr, "Olağandışı" } } },
            { "rarity_Rare", new() { { Lang.Ru, "Редкий" }, { Lang.En, "Rare" }, { Lang.Tr, "Nadir" } } },
            { "rarity_Epic", new() { { Lang.Ru, "Эпический" }, { Lang.En, "Epic" }, { Lang.Tr, "Epik" } } },
            { "rarity_Legendary", new() { { Lang.Ru, "Легендарный" }, { Lang.En, "Legendary" }, { Lang.Tr, "Efsanevi" } } },
            { "rarity_Mythic", new() { { Lang.Ru, "Мифический" }, { Lang.En, "Mythic" }, { Lang.Tr, "Mitik" } } },

            // Стартовый экран
            { "title", new() { { Lang.Ru, "ТАНКИ: ВЫЖИВАНИЕ" }, { Lang.En, "TANKS SURVIVAL" }, { Lang.Tr, "TANKLAR: HAYATTA KALMA" } } },
            { "subtitle", new() { { Lang.Ru, "Рогалик-выживалка: копи опыт, собирай детали танка, отбивайся от волн врагов" }, { Lang.En, "Roguelike survival: collect XP, gather tank parts, survive enemy waves" }, { Lang.Tr, "Roguelike hayatta kalma: XP topla, tank parçaları topla, düşman dalgalarına karşı direni" } } },
            { "play", new() { { Lang.Ru, "В БОЙ" }, { Lang.En, "INTO BATTLE" }, { Lang.Tr, "SAVAŞA GİR" } } },
            { "hint_desktop", new() { { Lang.Ru, "WASD — движение, мышь — прицел, Esc — пауза" }, { Lang.En, "WASD — move, mouse — aim, Esc — pause" }, { Lang.Tr, "WASD — hareket, fare — nişan, Esc — duraklat" } } },
            { "hint_mobile", new() { { Lang.Ru, "Джойстик — движение, башня целится сама" }, { Lang.En, "Joystick — move, turret aims automatically" }, { Lang.Tr, "Joystick — hareket, kule otomatik nişan alır" } } },
            { "record", new() { { Lang.Ru, "Рекорд: {0}" }, { Lang.En, "Record: {0}" }, { Lang.Tr, "Rekor: {0}" } } },
            { "record_label", new() { { Lang.Ru, "Рекорд:" }, { Lang.En, "Record:" }, { Lang.Tr, "Rekor:" } } },
            { "level_sep", new() { { Lang.Ru, " · уровень " }, { Lang.En, " · level " }, { Lang.Tr, " · seviye " } } },
            { "kills_sep", new() { { Lang.Ru, " · уничтожено " }, { Lang.En, " · destroyed " }, { Lang.Tr, " · imha " } } },
            { "score_sep", new() { { Lang.Ru, " · счёт " }, { Lang.En, " · score " }, { Lang.Tr, " · puan " } } },
            { "level_short", new() { { Lang.Ru, "уровень {0}" }, { Lang.En, "level {0}" }, { Lang.Tr, "seviye {0}" } } },
            { "kills_short", new() { { Lang.Ru, "уничтожено {0}" }, { Lang.En, "destroyed {0}" }, { Lang.Tr, "imha {0}" } } },
            { "score_short", new() { { Lang.Ru, "счёт {0}" }, { Lang.En, "score {0}" }, { Lang.Tr, "puan {0}" } } },
            { "leaderboard_btn", new() { { Lang.Ru, "ТАБЛИЦА ЛИДЕРОВ" }, { Lang.En, "LEADERBOARD" }, { Lang.Tr, "LİDER TABLOSU" } } },
            { "language_btn", new() { { Lang.Ru, "Язык: {0}" }, { Lang.En, "Lang: {0}" }, { Lang.Tr, "Dil: {0}" } } },

            // Панель прокачки
            { "level_up_title", new() { { Lang.Ru, "ПОВЫШЕНИЕ УРОВНЯ" }, { Lang.En, "LEVEL UP" }, { Lang.Tr, "SEVİYE ATLAMA" } } },
            { "reroll_btn", new() { { Lang.Ru, "Переброс вариантов: реклама {0} из {1}" }, { Lang.En, "Reroll choices: ad {0} of {1}" }, { Lang.Tr, "Seçenekleri değiştir: reklam {0} / {1}" } } },
            { "reroll_prefix", new() { { Lang.Ru, "Переброс вариантов: реклама " }, { Lang.En, "Reroll choices: ad " }, { Lang.Tr, "Seçenekleri değiştir: reklam " } } },
            { "reroll_mid", new() { { Lang.Ru, " из " }, { Lang.En, " of " }, { Lang.Tr, " / " } } },

            // Панель выбора детали
            { "part_found_title", new() { { Lang.Ru, "НАЙДЕНА ДЕТАЛЬ" }, { Lang.En, "PART FOUND" }, { Lang.Tr, "PARÇA BULUNDU" } } },
            { "equip_btn", new() { { Lang.Ru, "УСТАНОВИТЬ" }, { Lang.En, "EQUIP" }, { Lang.Tr, "TAK" } } },
            { "scrap_btn", new() { { Lang.Ru, "РАЗОБРАТЬ" }, { Lang.En, "SCRAP" }, { Lang.Tr, "PARÇALA" } } },
            { "current_equipped", new() { { Lang.Ru, "Сейчас установлено:\n{0}" }, { Lang.En, "Currently equipped:\n{0}" }, { Lang.Tr, "Şu an takılı:\n{0}" } } },
            { "nothing_equipped", new() { { Lang.Ru, "Сейчас установлено: ничего" }, { Lang.En, "Currently equipped: nothing" }, { Lang.Tr, "Şu an takılı: yok" } } },
            { "scrap_bonus", new() { { Lang.Ru, "Разбор детали: +{0} опыта" }, { Lang.En, "Scrap part: +{0} XP" }, { Lang.Tr, "Parçayı ayır: +{0} XP" } } },
            { "cmp_current", new() { { Lang.Ru, "ТЕКУЩАЯ" }, { Lang.En, "CURRENT" }, { Lang.Tr, "MEVCUT" } } },
            { "cmp_new", new() { { Lang.Ru, "НОВАЯ" }, { Lang.En, "NEW" }, { Lang.Tr, "YENİ" } } },
            { "cmp_stat", new() { { Lang.Ru, "ХАРАКТЕРИСТИКА" }, { Lang.En, "STAT" }, { Lang.Tr, "ÖZELLİK" } } },

            // Таблица лидеров
            { "leaderboard_title", new() { { Lang.Ru, "ТАБЛИЦА ЛИДЕРОВ" }, { Lang.En, "LEADERBOARD" }, { Lang.Tr, "LİDER TABLOSU" } } },
            { "login_btn", new() { { Lang.Ru, "ВОЙТИ" }, { Lang.En, "SIGN IN" }, { Lang.Tr, "GİRİŞ" } } },
            { "login_hint", new() { { Lang.Ru, "Вход нужен, чтобы попасть в общую таблицу и сохранять прогресс в облако" }, { Lang.En, "Sign in to enter global leaderboard and save progress to cloud" }, { Lang.Tr, "Genel sıralamaya girmek ve ilerlemeyi buluta kaydetmek için giriş yapın" } } },
            { "lb_loading", new() { { Lang.Ru, "Загрузка..." }, { Lang.En, "Loading..." }, { Lang.Tr, "Yükleniyor..." } } },
            { "lb_empty", new() { { Lang.Ru, "Таблица пока пуста — станьте первым!" }, { Lang.En, "Leaderboard is empty — be the first!" }, { Lang.Tr, "Sıralama boş — ilk siz olun!" } } },
            { "lb_own_default", new() { { Lang.Ru, "Сыграйте забег, чтобы попасть в таблицу!" }, { Lang.En, "Play a run to enter the leaderboard!" }, { Lang.Tr, "Sıralamaya girmek için bir maç oynayın!" } } },
            { "lb_own_line", new() { { Lang.Ru, "Ваше место: #{0} · счёт {1}" }, { Lang.En, "Your rank: #{0} · score {1}" }, { Lang.Tr, "Sıranız: #{0} · puan {1}" } } },
            { "lb_own_best", new() { { Lang.Ru, "Ваш лучший счёт: {0}" }, { Lang.En, "Your best score: {0}" }, { Lang.Tr, "En iyi puanınız: {0}" } } },
            { "lb_own_best_label", new() { { Lang.Ru, "Ваш лучший счёт:" }, { Lang.En, "Your best score:" }, { Lang.Tr, "En iyi puanınız:" } } },
            { "lb_place_label", new() { { Lang.Ru, "Ваше место:" }, { Lang.En, "Your rank:" }, { Lang.Tr, "Sıranız:" } } },
            { "lb_close", new() { { Lang.Ru, "ЗАКРЫТЬ" }, { Lang.En, "CLOSE" }, { Lang.Tr, "KAPAT" } } },

            // Пауза
            { "pause_title", new() { { Lang.Ru, "ПАУЗА" }, { Lang.En, "PAUSED" }, { Lang.Tr, "DURAKLATILDI" } } },
            { "resume_btn", new() { { Lang.Ru, "Продолжить" }, { Lang.En, "Resume" }, { Lang.Tr, "Devam Et" } } },
            { "restart_btn", new() { { Lang.Ru, "Заново" }, { Lang.En, "Restart" }, { Lang.Tr, "Yeniden Başla" } } },
            { "pause_lb_title", new() { { Lang.Ru, "ТАБЛИЦА ЛИДЕРОВ" }, { Lang.En, "LEADERBOARD" }, { Lang.Tr, "LİDER TABLOSU" } } },
            { "pause_btn", new() { { Lang.Ru, "ПАУЗА" }, { Lang.En, "PAUSE" }, { Lang.Tr, "DURDUR" } } },

            // Экран смерти
            { "game_over_title", new() { { Lang.Ru, "ТАНК УНИЧТОЖЕН" }, { Lang.En, "TANK DESTROYED" }, { Lang.Tr, "TANK YOK EDİLDİ" } } },
            { "go_stats", new() { { Lang.Ru, "Время: {0}\nУничтожено: {1}\nДостигнут уровень: {2}\nСчёт: {3}{4}" }, { Lang.En, "Time: {0}\nDestroyed: {1}\nLevel reached: {2}\nScore: {3}{4}" }, { Lang.Tr, "Süre: {0}\nİmha: {1}\nUlaşılan seviye: {2}\nPuan: {3}{4}" } } },
            { "new_record", new() { { Lang.Ru, "\nНОВЫЙ РЕКОРД!" }, { Lang.En, "\nNEW RECORD!" }, { Lang.Tr, "\nYENİ REKOR!" } } },
            { "revive_btn", new() { { Lang.Ru, "ВОЗРОДИТЬСЯ: реклама {0} из {1}" }, { Lang.En, "REVIVE: ad {0} of {1}" }, { Lang.Tr, "CANLAN: reklam {0} / {1}" } } },
            { "revive_prefix", new() { { Lang.Ru, "ВОЗРОДИТЬСЯ: реклама " }, { Lang.En, "REVIVE: ad " }, { Lang.Tr, "CANLAN: reklam " } } },
            { "revive_mid", new() { { Lang.Ru, " из " }, { Lang.En, " of " }, { Lang.Tr, " / " } } },
            { "again_btn", new() { { Lang.Ru, "ЗАНОВО" }, { Lang.En, "AGAIN" }, { Lang.Tr, "TEKRAR" } } },
            { "go_lb_btn", new() { { Lang.Ru, "ТАБЛИЦА ЛИДЕРОВ" }, { Lang.En, "LEADERBOARD" }, { Lang.Tr, "LİDER TABLOSU" } } },
            { "go_time", new() { { Lang.Ru, "Время:" }, { Lang.En, "Time:" }, { Lang.Tr, "Süre:" } } },
            { "go_kills", new() { { Lang.Ru, "Уничтожено:" }, { Lang.En, "Destroyed:" }, { Lang.Tr, "İmha:" } } },
            { "go_level", new() { { Lang.Ru, "Уровень:" }, { Lang.En, "Level:" }, { Lang.Tr, "Seviye:" } } },
            { "go_score", new() { { Lang.Ru, "Счёт:" }, { Lang.En, "Score:" }, { Lang.Tr, "Puan:" } } },

            // Тосты
            { "toast_part_equipped", new() { { Lang.Ru, "Установлено: {0} ({1})" }, { Lang.En, "Equipped: {0} ({1})" }, { Lang.Tr, "Takıldı: {0} ({1})" } } },
            { "toast_part_scrapped", new() { { Lang.Ru, "{0} разобрана (+{1} опыта)" }, { Lang.En, "{0} scrapped (+{1} XP)" }, { Lang.Tr, "{0} ayrıldı (+{1} XP)" } } },
            { "toast_revived", new() { { Lang.Ru, "Танк восстановлен!" }, { Lang.En, "Tank revived!" }, { Lang.Tr, "Tank yenilendi!" } } },
            { "toast_reroll_more", new() { { Lang.Ru, "Посмотрите ещё реклам: {0}" }, { Lang.En, "Watch more ads: {0}" }, { Lang.Tr, "Daha fazla reklam izleyin: {0}" } } },
            { "toast_medkit", new() { { Lang.Ru, "Аптечка: +{0} прочности" }, { Lang.En, "Medkit: +{0} HP" }, { Lang.Tr, "İlk yardım: +{0} HP" } } },

            // Музыка
            { "music_label", new() { { Lang.Ru, "Музыка" }, { Lang.En, "Music" }, { Lang.Tr, "Müzik" } } },
            { "music_on", new() { { Lang.Ru, "Вкл" }, { Lang.En, "On" }, { Lang.Tr, "Açık" } } },
            { "music_off", new() { { Lang.Ru, "Выкл" }, { Lang.En, "Off" }, { Lang.Tr, "Kapalı" } } },

            // Туториал
            { "tutorial_title", new() { { Lang.Ru, "КАК ИГРАТЬ" }, { Lang.En, "HOW TO PLAY" }, { Lang.Tr, "NASIL OYNANIR" } } },
            { "tutorial_text", new() { { Lang.Ru, "1. Двигайся джойстиком / WASD\n2. Собирай кристаллы опыта\n3. Выбирай карту улучшения\n4. Находи детали — Установи или Разбери\n5. Используй мифическую активку (Q)" }, { Lang.En, "1. Move with joystick / WASD\n2. Collect XP crystals\n3. Pick an upgrade card\n4. Find parts — Equip or Scrap\n5. Use the mythic active (Q)" }, { Lang.Tr, "1. Joystick / WASD ile hareket et\n2. Deneyim kristalleri topla\n3. Yükseltme kartı seç\n4. Parça bul — Tak veya Parçala\n5. Mitik yeteneği kullan (Q)" } } },
            { "tutorial_ok", new() { { Lang.Ru, "ПОНЯТНО" }, { Lang.En, "GOT IT" }, { Lang.Tr, "ANLADIM" } } },

            // Мифическая активка
            { "mythic_buff", new() { { Lang.Ru, "BUFF {0}с" }, { Lang.En, "BUFF {0}s" }, { Lang.Tr, "BUFF {0}sn" } } },
            { "mythic_cd", new() { { Lang.Ru, "КД {0}с" }, { Lang.En, "CD {0}s" }, { Lang.Tr, "Bekleme {0}sn" } } },
            { "mythic_ready", new() { { Lang.Ru, "Q - АКТИВКА" }, { Lang.En, "Q - ACTIVE" }, { Lang.Tr, "Q - AKTİF" } } },

            // Поддержка
            { "support_label", new() { { Lang.Ru, "Поддержка: {0}" }, { Lang.En, "Support: {0}" }, { Lang.Tr, "Destek: {0}" } } },
            { "support_copied", new() { { Lang.Ru, "Почта скопирована: {0}" }, { Lang.En, "Email copied: {0}" }, { Lang.Tr, "E-posta kopyalandı: {0}" } } },

            // Реклама
            { "ad_warning", new() { { Lang.Ru, "Реклама через {0}..." }, { Lang.En, "Ad in {0}..." }, { Lang.Tr, "{0} sn sonra reklam..." } } },
        };

        public static string T(string key, params object[] args)
        {
            if (!Table.TryGetValue(key, out var dict)) return key;
            if (!dict.TryGetValue(Current, out var str)) dict.TryGetValue(Lang.Ru, out str);
            if (str == null) str = key;
            return args.Length > 0 ? string.Format(str, args) : str;
        }
    }
}