using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TankGame.Data;
using TankGame.Player;
using TankGame.Enemies;
using TankGame.UI;
using YG;
using Random = UnityEngine.Random;

namespace TankGame.Core
{
    /// <summary>
    /// Центральный менеджер забега: состояния, таймер, опыт/уровни, реестр врагов.
    /// Управляет Time.timeScale (пауза, выбор улучшения, старт, смерть).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Флаг быстрого рестарта: после перезагрузки сцены сразу в бой, без стартового экрана.</summary>
        public static bool quickRestartNext;

        public TankController Player;
        public EnemySpawner Spawner;
        public UIController UI;
        public RunStats Stats;
        public PlayerParts Parts;

        public RunState State { get; private set; } = RunState.Ready;
        public float RunTime { get; private set; }
        public int Kills { get; private set; }
        public int Level { get; private set; } = 1;
        public float Xp { get; private set; }
        public float XpToNext { get; private set; }
        public Enemy CurrentBoss { get; private set; }

        public readonly List<Enemy> Enemies = new List<Enemy>();

        public event Action<RunState> StateChanged;
        public event Action<int, float, float> XpChanged;   // уровень, опыт, до следующего
        public event Action<int> KillCounted;
        public event Action<Enemy> BossSpawned;
        public event Action BossDefeated;

        int pendingLevelUps;
        float nextAdTime = 180f;

        void Awake()
        {
            Instance = this;
            XpToNext = XpNeed(1);
            // Гарантируем корректный начальный статус геймплея для debug-панели (красный до старта)
            YG2.GameplayStop();
        }

        public static float XpNeed(int level) => Mathf.Round(6f + level * 4f + level * level * 0.35f);

        void Update()
        {
            if (State != RunState.Playing) return;
            RunTime += Time.deltaTime;

            // Реклама каждые 3 минуты с предупреждением за 15 сек (требование)
            if (RunTime >= nextAdTime - 15f && RunTime < nextAdTime)
            {
                int sec = Mathf.CeilToInt(nextAdTime - RunTime);
                UI?.ShowAdWarning(sec);
            }
            else if (RunTime >= nextAdTime)
            {
                UI?.HideAdWarning();
                // Показываем только если всё ещё в игре (не успели уйти в паузу/выбор).
                // Сначала уходим в паузу (логическая пауза по 4.4), реклама поверх паузы.
                if (State == RunState.Playing)
                {
                    SetState(RunState.Paused);
                    YG2.InterstitialAdvShow();
                }
                nextAdTime += 180f;
            }
            else
            {
                UI?.HideAdWarning();
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                SetState(RunState.Paused);
        }

        public void SetState(RunState newState)
        {
            if (State == newState) return;
            State = newState;
            ApplyTimeScale(newState == RunState.Playing ? 1f : 0f);
            StateChanged?.Invoke(newState);
            UpdateGameplay(newState);
            if (newState != RunState.Playing) UI?.HideAdWarning();
        }

        void UpdateGameplay(RunState s)
        {
            // 1.19.3 Разметка геймплея: start только в Playing, stop во всех остальных
            if (s == RunState.Playing) YG2.GameplayStart();
            else YG2.GameplayStop();
        }

        /// <summary>
        /// Если сейчас идёт реклама, плагин держит timeScale=0 и при закрытии восстановит
        /// СВОЁ сохранённое значение. Поэтому менять надо через PauseGameYG.SetState —
        /// иначе установка после рекламы будет затёрта (баг «всё на паузе после возрождения»).
        /// </summary>
        void ApplyTimeScale(float scale)
        {
            if (YG2.isPauseGame && PauseGameYG.inst != null)
                PauseGameYG.SetState(scale, AudioListener.pause, Cursor.visible);
            else
                Time.timeScale = scale;
        }

        public void StartRun()
        {
            RunTime = 0f;
            Kills = 0;
            Level = 1;
            Xp = 0f;
            XpToNext = XpNeed(1);
            XpChanged?.Invoke(Level, Xp, XpToNext);
            KillCounted?.Invoke(Kills);
            ProgressSaver.RunStarted();
            nextAdTime = 180f;
            UI?.HideAdWarning();
            SetState(RunState.Playing);
            MusicManager.Instance?.TryPlay();
        }

        public void Resume() => SetState(RunState.Playing);

        public void AddXp(float raw)
        {
            if (State == RunState.GameOver) return;
            Xp += raw * Stats.Get(StatType.XpGain);

            bool leveled = false;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                XpToNext = XpNeed(Level);
                pendingLevelUps++;
                leveled = true;
            }
            XpChanged?.Invoke(Level, Xp, XpToNext);

            if (leveled)
            {
                // требование платформы: сохранение сразу после действия игрока
                ProgressSaver.RunProgress(Level, Kills, RunTime);
                if (State == RunState.Playing) OpenLevelUp();
            }
        }

        void OpenLevelUp()
        {
            SetState(RunState.LevelUp);
            UI.ShowLevelUp(UpgradeSystem.RollChoices(3));
        }

        public void ApplyUpgrade(UpgradeData up)
        {
            Stats.AddUpgrade(up);
            UpgradeSystem.MarkTaken(up);
            pendingLevelUps = Mathf.Max(0, pendingLevelUps - 1);
            if (pendingLevelUps > 0) OpenLevelUp();
            else SetState(RunState.Playing);
        }

        /// <summary>Пауза и диалог: установить найденную деталь или разобрать за опыт.</summary>
        public void OpenPartChoice(TankPartData part)
        {
            if (State != RunState.Playing || part == null) return;
            SetState(RunState.Choice);
            UI.ShowPartChoice(part);
        }

        public void ConfirmPartChoice(bool equip)
        {
            if (State != RunState.Choice) return;
            var part = UI.CurrentChoicePart;
            int bonus = 5 + Level;

            UI.HidePartChoice();
            SetState(RunState.Playing);

            if (part != null)
            {
                if (equip)
                {
                    Player.Parts.ForceEquip(part);
                    UI.ShowToast(LocalizationManager.T("toast_part_equipped", part.GetTitle(), RarityInfo.Name(part.rarity)));
                    ProgressSaver.RunProgress(Level, Kills, RunTime);
                }
                else
                {
                    UI.ShowToast(LocalizationManager.T("toast_part_scrapped", part.GetTitle(), bonus));
                }
            }

            // опыт начисляем уже в состоянии Playing, чтобы корректно открылись отложенные уровни
            if (!equip && part != null) AddXp(bonus);
            if (pendingLevelUps > 0 && State == RunState.Playing) OpenLevelUp();
        }

        // ============ НАГРАДЫ ЗА РЕКЛАМУ: ПЕРЕБРОС И ВОЗРОЖДЕНИЕ ============

        // Переброс улучшений: 1-й переброс — 1 реклама, 2-й — 2 и т.д.
        public int RerollsUsed { get; private set; }
        public int RerollAdProgress { get; private set; }
        public int RerollAdCost => RerollsUsed + 1;

        // Возрождение: каждое следующее стоит на одну рекламу больше
        public int RevivesUsed { get; private set; }
        public int ReviveAdProgress { get; private set; }
        public int ReviveAdCost => RevivesUsed + 1;

        public void TryReroll()
        {
            if (State != RunState.LevelUp) return;
            YG2.RewardedAdvShow("reroll", OnRerollAdWatched);
        }

        void OnRerollAdWatched()
        {
            RerollAdProgress++;
            if (RerollAdProgress >= RerollAdCost)
            {
                RerollsUsed++;
                RerollAdProgress = 0;
                YG2.SaveProgress();
                OpenLevelUp(); // переразыгрывает три карточки и обновляет панель
            }
            else
            {
                UI.ShowToast(LocalizationManager.T("toast_reroll_more", RerollAdCost - RerollAdProgress));
                UI.RefreshAdButtons();
            }
        }

        public void TryRevive()
        {
            if (State != RunState.GameOver) return;
            YG2.RewardedAdvShow("revive", OnReviveAdWatched);
        }

        void OnReviveAdWatched()
        {
            ReviveAdProgress++;
            if (ReviveAdProgress >= ReviveAdCost) DoRevive();
            else
            {
                UI.ShowToast(LocalizationManager.T("toast_reroll_more", ReviveAdCost - ReviveAdProgress));
                UI.RefreshAdButtons();
            }
        }

        void DoRevive()
        {
            RevivesUsed++;
            ReviveAdProgress = 0;

            // 60% прочности, 3 секунды неуязвимости и чистое пространство вокруг
            Player.Revive(0.6f, 3f);
            PushEnemiesAway(6f);

            SetState(RunState.Playing);
            UI.ShowToast(LocalizationManager.T("toast_revived"));
            MusicManager.Instance?.ResumeAfterRevive();
            // 4.2 Сохраняем прогресс после возврата с рекламы
            YG2.SaveProgress();
        }

        void PushEnemiesAway(float minDistance)
        {
            Vector3 center = Player.transform.position;
            for (int i = 0; i < Enemies.Count; i++)
            {
                var e = Enemies[i];
                if (e == null || !e.IsAlive) continue;
                Vector2 d = e.transform.position - center;
                float dist = d.magnitude;
                if (dist < minDistance)
                {
                    Vector2 dir = dist > 0.01f ? d / dist : Random.insideUnitCircle.normalized;
                    e.transform.position = center + (Vector3)(dir * minDistance);
                }
            }
        }

        public void AddEnemy(Enemy e)
        {
            if (!Enemies.Contains(e)) Enemies.Add(e);
        }

        public void RemoveEnemy(Enemy e) => Enemies.Remove(e);

        public void NotifyBossSpawned(Enemy e)
        {
            CurrentBoss = e;
            BossSpawned?.Invoke(e);
        }

        public void RegisterKill(Enemy e)
        {
            Kills++;
            KillCounted?.Invoke(Kills);
            if (e.Data != null && e.Data.isBoss && CurrentBoss == e)
            {
                CurrentBoss = null;
                BossDefeated?.Invoke();
            }
        }

        public bool LastRunWasRecord { get; private set; }
        public int LastRunScore { get; private set; }

        public int CurrentScore => ProgressSaver.Score(Kills, RunTime);

        public void ReportPlayerDeath()
        {
            if (State == RunState.GameOver) return;
            SetState(RunState.GameOver);
            LastRunScore = ProgressSaver.Score(Kills, RunTime);
            LastRunWasRecord = ProgressSaver.RunEnded(RunTime, Kills, Level);
            LeaderboardBridge.Submit(LastRunScore);
            StartCoroutine(DeathPanelRoutine());
        }

        IEnumerator DeathPanelRoutine()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            if (UI != null) UI.ShowGameOver();
            // Межстраничная реклама в логической паузе (после смерти) — обязательная
            // монетизация Яндекс Игр. Плагин сам следит за частотой показа.
            YG2.InterstitialAdvShow();
        }

        public void RestartRun()
        {
            quickRestartNext = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        void OnApplicationFocus(bool hasFocus)
        {
            AudioListener.pause = !hasFocus;
            if (!hasFocus)
            {
                if (State == RunState.Playing) YG2.GameplayStop();
                if (State == RunState.Playing) SetState(RunState.Paused);
            }
            else
            {
                // возврат в игру: если уже Playing (например после рекламы) — стартуем геймплей
                if (State == RunState.Playing) YG2.GameplayStart();
            }
            if (!hasFocus) MusicManager.Instance?.PauseForSystem();
            else MusicManager.Instance?.ResumeIfNeeded();
        }

        void OnApplicationPause(bool pauseStatus)
        {
            AudioListener.pause = pauseStatus;
            if (pauseStatus)
            {
                if (State == RunState.Playing) YG2.GameplayStop();
                if (State == RunState.Playing) SetState(RunState.Paused);
            }
            else
            {
                if (State == RunState.Playing) YG2.GameplayStart();
            }
            if (pauseStatus) MusicManager.Instance?.PauseForSystem();
            else MusicManager.Instance?.ResumeIfNeeded();
        }
    }
}
