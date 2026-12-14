using System;
using YG;
using YG.Utils.LB;

namespace TankGame.Core
{
    /// <summary>
    /// Мост к лидерборду Яндекса. Техническое имя таблицы в Консоли: "score".
    /// Методы плагина сами проверяют авторизацию: для гостей отправка тихо не выполняется.
    /// </summary>
    public static class LeaderboardBridge
    {
        public const string LeaderboardName = "score";

        /// <summary>Отправить счёт в общую таблицу (только для авторизованных игроков).</summary>
        public static void Submit(int score)
        {
            if (score <= 0) return;
            YG2.SetLeaderboard(LeaderboardName, score);
        }

        /// <summary>Запросить верх таблицы. Колбэк придёт на главном потоке.</summary>
        public static void FetchTop(Action<LBData> onLoaded, int top = 10)
        {
            void Handler(LBData data)
            {
                YG2.onGetLeaderboard -= Handler;
                onLoaded?.Invoke(data);
            }
            YG2.onGetLeaderboard += Handler;
            YG2.GetLeaderboard(LeaderboardName, top, 3);
        }
    }
}
