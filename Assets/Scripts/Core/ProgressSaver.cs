using UnityEngine;
using YG;
using TankGame.Core;

namespace YG
{
    /// <summary>Наши поля в облачных сохранениях плагина (partial-расширение SavesYG).</summary>
    public partial class SavesYG
    {
        public float bestTime = 0f;
        public int bestKills = 0;
        public int bestLevel = 0;
        public int bestScore = 0;
        public int totalRuns = 0;
        public string lang = "";
        public float musicVolume = 0.1f;
    }
}

namespace TankGame.Core
{
    /// <summary>
    /// Сохранение прогресса в облако Яндекса. Требование платформы:
    /// прогресс сохраняется сразу после действия игрока (уровень, деталь, конец забега).
    /// </summary>
    public static class ProgressSaver
    {
        public static bool HasRecord => YG2.saves.bestTime > 0f;

        /// <summary>Строка рекорда для интерфейса.</summary>
        public static string RecordLine
        {
            get
            {
                if (!HasRecord) return "";
                int m = (int)(YG2.saves.bestTime / 60f);
                int s = (int)(YG2.saves.bestTime % 60f);
                return LocalizationManager.T("record", m.ToString("00") + ":" + s.ToString("00")
                    + " · " + LocalizationManager.T("level_short", YG2.saves.bestLevel)
                    + " · " + LocalizationManager.T("kills_short", YG2.saves.bestKills)
                    + " · " + LocalizationManager.T("score_short", YG2.saves.bestScore));
            }
        }

        /// <summary>Итоговый счёт забега: уничтоженные — основной вклад, время — вдвое слабее.</summary>
        public static int Score(int kills, float time) => kills * 100 + (int)(time * 2f);

        public static void RunStarted()
        {
            YG2.saves.totalRuns++;
            Save();
        }

        /// <summary>Актуализация рекордов после действия внутри забега (уровень, деталь).</summary>
        public static void RunProgress(int level, int kills, float time)
        {
            bool changed = false;
            int score = Score(kills, time);
            if (level > YG2.saves.bestLevel) { YG2.saves.bestLevel = level; changed = true; }
            if (kills > YG2.saves.bestKills) { YG2.saves.bestKills = kills; changed = true; }
            if (time > YG2.saves.bestTime) { YG2.saves.bestTime = time; changed = true; }
            if (score > YG2.saves.bestScore) { YG2.saves.bestScore = score; changed = true; }
            if (changed) Save();
        }

        /// <summary>Конец забега. Возвращает true, если установлен новый рекорд времени.</summary>
        public static bool RunEnded(float time, int kills, int level)
        {
            bool newRecord = time > YG2.saves.bestTime;
            RunProgress(level, kills, time);
            return newRecord;
        }

        static void Save() => YG2.SaveProgress();
    }
}
