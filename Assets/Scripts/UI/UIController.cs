using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TankGame.Core;
using TankGame.Data;
using TankGame.Enemies;
using YG;

namespace TankGame.UI
{
    /// <summary>Весь интерфейс создаётся кодом: HUD, панели старта/паузы/прокачки/смерти, тосты.</summary>
    public class UIController : MonoBehaviour
    {
        GameManager gm;
        Canvas canvas;

        Image hpFill, xpFill, bossFill;
        Text hpText, timerText, killsText, levelText, bossNameText;
        Text levelLabelText;
        Text scoreValueText;
        GameObject bossBarRoot, startPanel, levelUpPanel, partChoicePanel, pausePanel, gameOverPanel, tutorialPanel;
        RectTransform cardsRow, toastHost;
        Text pcNewText, pcCurrentText;
        GameObject pcNewStatsRoot, pcCurStatsRoot;
        Image pcNewCardBg, pcCurCardBg;
        Text rerollBtnText, reviveBtnText;
        Text rerollLabel1, rerollNum1, rerollMid, rerollNum2;
        Text reviveLabel1, reviveNum1, reviveMid, reviveNum2;
        TankPartData choicePart;
        List<UpgradeData> lastLevelUpChoices;
        // Сравнение характеристик
        GameObject comparisonRoot;
        readonly List<ComparisonRow> comparisonRows = new List<ComparisonRow>();
        class ComparisonRow { public Text leftVal; public Text rightVal; public Text nameTxt; public float curVal; public float newVal; public bool isPercent; }

        // Таблица лидеров и авторизация
        GameObject leaderboardPanel, loginBtnGo, loginHintGo;
        Text lbStatusText, lbOwnLine;
        Text lbOwnLabel; // ярлык "Ваш лучший счёт:" (Bulatov)
        readonly List<GameObject> lbRows = new List<GameObject>();
        readonly List<GameObject> pauseLbRows = new List<GameObject>();
        readonly List<GameObject> gameOverLbRows = new List<GameObject>();
        Text pauseLbOwn;
        Text pauseOwnLabel;
        Text gameOverLbOwn;
        Text gameOverOwnLabel;
        bool lastAuthState;
        readonly List<RectTransform> toasts = new List<RectTransform>();
        readonly Image[] partIcons = new Image[3];
        readonly Text[] partLabels = new Text[3];

        // Язык
        Button startLangBtn, pauseLangBtn;
        Text startLangBtnText, pauseLangBtnText;

        // Музыка
        Slider startMusicSlider, pauseMusicSlider, gameOverMusicSlider;
        Text startMusicLabel, pauseMusicLabel, gameOverMusicLabel;
        Image startMusicIcon, pauseMusicIcon, gameOverMusicIcon;

        // Мифическая активка
        Button mythicBtn;
        Text mythicBtnText;
        Image mythicBtnIcon;
        Image mythicCooldownFill;

        // Реклама — предупреждение 15с
        GameObject adWarningRoot;
        Text adWarningText;
        Text adWarningNumber;
        Text adWarningSuffix;
        int lastAdWarningSeconds = -1;

        // Рекорд на стартовом экране
        Text recordTimeText, recordLevelText, recordKillsText, recordScoreText;

        // Стартовый экран
        Text startTitle, startSubtitle, startPlayBtn, startHint, startRecord, startLbBtn;

        // Панель прокачки
        Text levelUpTitle;

        // Панель выбора детали
        Text partChoiceTitle, equipBtnText, scrapBtnText;

        // Таблица лидеров
        Text lbTitle, lbCloseBtnText;

        // Пауза
        Text pauseTitle, pauseResumeBtn, pauseRestartBtn, pauseLbTitle;
        Button hudPauseBtn;
        Text hudPauseBtnText;
        Text supportBtnText, startSupportText;

        // Экран смерти
        Text gameOverTitle, gameOverAgainBtn, gameOverLbBtn;
        Text goTimeLabel, goKillsLabel, goLevelLabel, goScoreLabel;
        Text gameOverTimeValue, gameOverKillsValue, gameOverLevelValue, gameOverScoreValue;
        Text gameOverReviveBtn;

        public static UIController Create()
        {
            var go = new GameObject("UI");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var ui = go.AddComponent<UIController>();
            ui.canvas = canvas;
            ui.Build();
            return ui;
        }

        static Font DefaultFont
        {
            get
            {
                if (_defaultFont == null)
                {
                    _defaultFont = Resources.Load<Font>("Fonts/BulatovSPDemo");
                    if (_defaultFont == null)
                    {
                        Debug.LogWarning("[UIController] Custom font not found, using built-in");
                        _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    }
                    else
                    {
                        _defaultFont.RequestCharactersInTexture("0123456789АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.:/+-=%()", 14);
                        _defaultFont.RequestCharactersInTexture("0123456789АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.:/+-=%()", 20);
                        _defaultFont.RequestCharactersInTexture("0123456789АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.:/+-=%()", 34);
                        _defaultFont.RequestCharactersInTexture("0123456789АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz.:/+-=%()", 56);
                    }
                }
                return _defaultFont;
            }
        }
        static Font _defaultFont;

        static Font DigitsFont
        {
            get
            {
                if (_digitsFont == null)
                {
                    _digitsFont = Resources.Load<Font>("Fonts/AtariFontFullVersion");
                    if (_digitsFont == null)
                    {
                        Debug.LogWarning("[UIController] Atari font not found, using default font for digits");
                        _digitsFont = DefaultFont;
                    }
                    else
                    {
                        _digitsFont.RequestCharactersInTexture("0123456789.:/+-#% ", 14);
                        _digitsFont.RequestCharactersInTexture("0123456789.:/+-#% ", 20);
                        _digitsFont.RequestCharactersInTexture("0123456789.:/+-#% ", 34);
                        _digitsFont.RequestCharactersInTexture("0123456789.:/+-#% ", 56);
                    }
                }
                return _digitsFont;
            }
        }
        static Font _digitsFont;

        public void Init(GameManager manager)
        {
            gm = manager;
            gm.StateChanged += OnStateChanged;
            gm.XpChanged += OnXp;
            gm.KillCounted += OnKills;
            gm.BossSpawned += OnBossSpawned;
            gm.BossDefeated += OnBossDefeated;

            var player = gm.Player;
            player.HpChanged += OnHp;
            player.Parts.Changed += RefreshParts;

            VirtualJoystick.Setup(canvas);

            RefreshParts();
            OnXp(1, 0f, GameManager.XpNeed(1));
            OnHp(player.Hp, player.MaxHp);
            OnKills(0);
            HideAllPanels();
            SetPanel(startPanel, true);
            // 6.8 Туториал при первом запуске
            if (!PlayerPrefs.HasKey("tutorialShown"))
            {
                SetPanel(tutorialPanel, true);
            }
            if (hudPauseBtn != null) hudPauseBtn.gameObject.SetActive(false);
            // синхронизировать слайдеры музыки с сохранённой громкостью
            float vol = MusicManager.Instance != null ? MusicManager.Instance.Volume : 0.1f;
            SyncMusicSliders(vol);
        }

        void Update()
        {
            VirtualJoystick.Tick();

            // 6.8 Запасной способ закрыть туториал — любая клавиша/тап
            if (tutorialPanel != null && tutorialPanel.activeSelf)
            {
                bool dismiss = false;
                if (UnityEngine.InputSystem.Keyboard.current != null &&
                    (UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame ||
                     UnityEngine.InputSystem.Keyboard.current.enterKey.wasPressedThisFrame ||
                     UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame ||
                     UnityEngine.InputSystem.Keyboard.current.numpadEnterKey.wasPressedThisFrame))
                    dismiss = true;
                if (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.wasPressedThisFrame)
                    dismiss = true;
                if (UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                    dismiss = true;
                if (dismiss) { SetPanel(tutorialPanel, false); PlayerPrefs.SetInt("tutorialShown", 1); PlayerPrefs.Save(); }
            }

            // реакция на авторизацию (диалог закрывается асинхронно) — безопасно для старта когда YG2 ещё не инициализирован
            if (YG2.player != null && YG2.player.auth != lastAuthState) RefreshAuthControls();
            if (gm == null) return;

            if (gm != null)
            {
                timerText.text = LocalizationManager.T("time_format", (int)(gm.RunTime / 60f), (int)(gm.RunTime % 60f));
                if (killsText != null) killsText.text = gm.Kills.ToString();
                if (scoreValueText != null) scoreValueText.text = gm.CurrentScore.ToString();
            }

            if (gm != null && gm.CurrentBoss != null)
            {
                if (!bossBarRoot.activeSelf) bossBarRoot.SetActive(true);
                float frac = Mathf.Clamp01(gm.CurrentBoss.Hp / Mathf.Max(1f, gm.CurrentBoss.MaxHp));
                bossFill.rectTransform.anchorMax = new Vector2(frac, 1f);
            }
            else if (bossBarRoot.activeSelf)
            {
                bossBarRoot.SetActive(false);
            }
            // мифическая активка
            if (mythicBtn != null)
            {
                var mc = FindObjectOfType<TankGame.Player.MythicController>();
                bool show = mc != null && mc.IsMythicBarrel && gm != null && gm.State == RunState.Playing;
                if (mythicBtn.gameObject.activeSelf != show) mythicBtn.gameObject.SetActive(show);
                if (show)
                {
                    float cd = mc.CooldownRemaining;
                    float buff = mc.BuffRemaining;
                    if (buff > 0.1f) mythicBtnText.text = LocalizationManager.T("mythic_buff", Mathf.CeilToInt(buff));
                    else if (cd > 0.1f) mythicBtnText.text = LocalizationManager.T("mythic_cd", Mathf.CeilToInt(cd));
                    else mythicBtnText.text = LocalizationManager.T("mythic_ready");
                    if (mythicCooldownFill != null)
                    {
                        float fill = mc.CooldownTotal > 0.1f ? cd / mc.CooldownTotal : 0f;
                        mythicCooldownFill.fillAmount = fill;
                        mythicCooldownFill.gameObject.SetActive(fill > 0.01f);
                    }
                    mythicBtn.interactable = cd <= 0.1f;
                }
            }
            // кнопка паузы HUD — только в игре
            if (hudPauseBtn != null)
            {
                bool showPause = gm != null && gm.State == RunState.Playing;
                if (hudPauseBtn.gameObject.activeSelf != showPause) hudPauseBtn.gameObject.SetActive(showPause);
            }
        }

        // ================= СОБЫТИЯ =================

        void OnStateChanged(RunState s)
        {
            switch (s)
            {
                case RunState.Ready:
                    HideAllPanels();
                    SetPanel(startPanel, true);
                    RefreshAllTexts();
                    break;
                case RunState.Playing:
                    HideAllPanels();
                    break;
                case RunState.Paused:
                    SetPanel(pausePanel, true);
                    RefreshPauseBoard();
                    RefreshAllTexts();
                    break;
                default:
                    break;
            }
            if (hudPauseBtn != null) hudPauseBtn.gameObject.SetActive(s == RunState.Playing);
        }

        void OnHp(float hp, float max)
        {
            float frac = max > 0f ? Mathf.Clamp01(hp / max) : 0f;
            hpFill.rectTransform.anchorMax = new Vector2(frac, 1f);
            hpFill.color = Color.Lerp(new Color(0.9f, 0.25f, 0.2f), new Color(0.35f, 0.85f, 0.35f), frac);
            hpText.text = LocalizationManager.T("hp_format", Mathf.CeilToInt(Mathf.Max(0f, hp)), Mathf.CeilToInt(max));
        }

        void OnXp(int level, float xp, float need)
        {
            float frac = need > 0f ? Mathf.Clamp01(xp / need) : 0f;
            xpFill.rectTransform.anchorMax = new Vector2(frac, 1f);
            if (levelText != null) levelText.text = level.ToString();
        }

        void OnKills(int kills)
        {
            if (killsText != null) killsText.text = kills.ToString();
            if (scoreValueText != null) scoreValueText.text = (gm != null ? gm.CurrentScore : 0).ToString();
        }

        void OnBossSpawned(Enemy boss)
        {
            bossNameText.text = boss.Data != null ? boss.Data.GetDisplayName() : LocalizationManager.T("boss_generic");
            bossBarRoot.SetActive(true);
        }

        void OnBossDefeated() => bossBarRoot.SetActive(false);

        void RefreshParts()
        {
            for (int i = 0; i < 3; i++)
            {
                var part = gm.Player.Parts.Get((PartType)i);
                if (part == null)
                {
                    partIcons[i].sprite = SpriteAtlas.White;
                    partIcons[i].color = new Color(1f, 1f, 1f, 0.12f);
                    partLabels[i].text = PartTypeInfo.Name((PartType)i);
                }
                else
                {
                    partIcons[i].sprite = GetPartIcon(part.iconName);
                    partIcons[i].color = RarityInfo.ColorOf(part.rarity);
                    partLabels[i].text = part.GetTitle();
                }
            }
        }

        // Спрайт иконки детали; если не найден — белый квадрат.
        static Sprite GetPartIcon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return SpriteAtlas.White;
            Sprite sp = SpriteAtlas.Get(iconName);
            return sp != null ? sp : SpriteAtlas.White;
        }

        // ================= ПАНЕЛИ =================

        public void ShowLevelUp(List<UpgradeData> choices)
        {
            lastLevelUpChoices = choices;
            SetPanel(levelUpPanel, true);
            for (int i = cardsRow.childCount - 1; i >= 0; i--)
                Destroy(cardsRow.GetChild(i).gameObject);

            // 1.10 Адаптивность: уменьшаем карточки на узких/низких экранах и мобильных, чтобы не было обрезки
            bool isMobile = (YG2.envir != null && (YG2.envir.isMobile || YG2.envir.isTablet)) || Application.isMobilePlatform || Screen.width < 1100 || Screen.height < 720;
            bool isVeryNarrow = Screen.width < 850 || Screen.height < 600;
            float cardW = isVeryNarrow ? 200f : isMobile ? 240f : 300f;
            float cardH = isVeryNarrow ? 300f : isMobile ? 340f : 400f;
            float spacing = isVeryNarrow ? 210f : isMobile ? 250f : 330f;
            int titleSize = isVeryNarrow ? 16 : 22;
            int raritySize = isVeryNarrow ? 14 : 17;
            int statSize = isVeryNarrow ? 14 : 18;

            for (int i = 0; i < choices.Count; i++)
            {
                var up = choices[i];
                var cardGo = new GameObject("card", typeof(RectTransform), typeof(Image), typeof(Button));
                cardGo.transform.SetParent(cardsRow, false);
                var cr = cardGo.GetComponent<RectTransform>();
                cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0.5f);
                cr.sizeDelta = new Vector2(cardW, cardH);
                cr.anchoredPosition = new Vector2((i - (choices.Count - 1) * 0.5f) * spacing, 0f);

                var cardImg = cardGo.GetComponent<Image>();
                cardImg.sprite = SpriteAtlas.White;
                cardImg.color = RarityInfo.ColorOf(up.rarity) * 0.85f;

                var btn = cardGo.GetComponent<Button>();
                btn.targetGraphic = cardImg;
                UpgradeData captured = up;
                btn.onClick.AddListener(() => gm.ApplyUpgrade(captured));

                var inner = MakeImage(cardGo.transform, "inner", new Color(0.12f, 0.15f, 0.13f, 0.97f));
                Stretch(inner.rectTransform, 5f, 5f, -5f, -5f);

                var rarityT = MakeText(inner.transform, "rarity", LocalizationManager.T("rarity_" + up.rarity) ?? RarityInfo.Name(up.rarity), raritySize, RarityInfo.ColorOf(up.rarity));
                Stretch(rarityT.rectTransform, -8f, -30f, 8f, -8f);

                var titleT = MakeText(inner.transform, "title", up.GetTitle(), titleSize, Color.white);
                titleT.alignment = TextAnchor.UpperCenter;
                titleT.horizontalOverflow = HorizontalWrapMode.Wrap;
                titleT.verticalOverflow = VerticalWrapMode.Overflow;
                titleT.resizeTextForBestFit = false;
                Stretch(titleT.rectTransform, -8f, -115f, 8f, -34f);

                //var descT = MakeText(inner.transform, "desc", up.GetDesc(), 18, new Color(0.75f, 0.78f, 0.75f));
                //Stretch(descT.rectTransform, -8f, -195f, 8f, -84f);

                // Моды — одна строка на мод: "Название: +значение" с цифрами в Atari
                // Контейнер закреплён у нижнего края карточки, элементы растут вверх
                var modsRoot = new GameObject("mods", typeof(RectTransform), typeof(VerticalLayoutGroup));
                modsRoot.transform.SetParent(inner.transform, false);
                var modsRect = modsRoot.GetComponent<RectTransform>();
                modsRect.anchorMin = new Vector2(0f, 0f);
                modsRect.anchorMax = new Vector2(1f, 0f);
                modsRect.pivot = new Vector2(0.5f, 0f);
                modsRect.anchoredPosition = new Vector2(0f, 10f); // у низа карточки
                modsRect.sizeDelta = new Vector2(0f, 120f);
                var vLayout = modsRoot.GetComponent<VerticalLayoutGroup>();
                vLayout.spacing = 4f;
                vLayout.childAlignment = TextAnchor.LowerCenter; // растем вверх от низа
                vLayout.childControlWidth = true;
                vLayout.childControlHeight = true;
                vLayout.childForceExpandWidth = false;
                vLayout.childForceExpandHeight = false;

                foreach (var m in up.mods)
                {
                    var modRow = new GameObject("mod", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                    modRow.transform.SetParent(modsRoot.transform, false);
                    var hLayout = modRow.GetComponent<HorizontalLayoutGroup>();
                    hLayout.spacing = 4f;
                    hLayout.childAlignment = TextAnchor.MiddleCenter;
                    hLayout.childControlWidth = true;
                    hLayout.childControlHeight = true;
                    hLayout.childForceExpandWidth = false;
                    hLayout.childForceExpandHeight = false;

                    // Название стата (Bulatov) + значение (Atari) в одной строке через HorizontalLayoutGroup
                    string statName = LocalizationManager.Current switch
                    {
                        LocalizationManager.Lang.En => StatNamesEn.Get(m.type),
                        LocalizationManager.Lang.Tr => StatNamesTr.Get(m.type),
                        _ => StatNamesRu.Get(m.type),
                    };
                    bool asPercent = m.isPercent || m.type == StatType.Armor || m.type == StatType.CritChance || m.type == StatType.CritDamage || m.type == StatType.XpGain;
                    float shown = asPercent ? m.value * 100f : m.value;
                    string sign = m.value >= 0f ? "+" : "-";
                    string num = sign + Mathf.Abs(shown).ToString("0.##") + (asPercent ? "%" : "");

                    // Название (Bulatov)
                    var nameT = MakeText(modRow.transform, "name", statName + ": ", statSize, new Color(0.85f, 0.9f, 0.85f));
                    nameT.alignment = TextAnchor.MiddleRight;
                    var nameLe = nameT.gameObject.AddComponent<LayoutElement>();
                    nameLe.preferredHeight = 22f;

                    // Значение (Atari) — шире чтобы не переносилось в столбик
                    var valueT = MakeDigitsText(modRow.transform, "value", num, statSize, Color.white);
                    valueT.alignment = TextAnchor.MiddleLeft;
                    valueT.horizontalOverflow = HorizontalWrapMode.Overflow;
                    valueT.verticalOverflow = VerticalWrapMode.Overflow;
                    var valueLe = valueT.gameObject.AddComponent<LayoutElement>();
                    valueLe.preferredWidth = 48f;
                    valueLe.minWidth = 36f;
                    valueLe.preferredHeight = 22f;
                }
            }

            RefreshAdButtons();
        }

        /// <summary>Обновляет надписи стоимости на рекламных кнопках (переброс и возрождение).</summary>
        public void RefreshAdButtons()
        {
            if (gm == null) return;
            if (rerollLabel1 != null) rerollLabel1.text = LocalizationManager.T("reroll_prefix");
            if (rerollMid != null) rerollMid.text = LocalizationManager.T("reroll_mid");
            if (rerollNum1 != null) rerollNum1.text = (gm.RerollAdProgress + 1).ToString();
            if (rerollNum2 != null) rerollNum2.text = gm.RerollAdCost.ToString();
            // совместимость для старых вызовов
            if (rerollBtnText != null && rerollLabel1 == null)
                rerollBtnText.text = LocalizationManager.T("reroll_btn", gm.RerollAdProgress + 1, gm.RerollAdCost);
            if (reviveLabel1 != null) reviveLabel1.text = LocalizationManager.T("revive_prefix");
            if (reviveMid != null) reviveMid.text = LocalizationManager.T("revive_mid");
            if (reviveNum1 != null) reviveNum1.text = (gm.ReviveAdProgress + 1).ToString();
            if (reviveNum2 != null) reviveNum2.text = gm.ReviveAdCost.ToString();
            // совместимость для старых вызовов
            if (reviveBtnText != null && reviveLabel1 == null)
                reviveBtnText.text = LocalizationManager.T("revive_btn", gm.ReviveAdProgress + 1, gm.ReviveAdCost);
        }

        public TankPartData CurrentChoicePart => choicePart;

        public void ShowPartChoice(TankPartData part)
        {
            choicePart = part;

            // Заголовок новой детали — перенос слов, карточка цвета редкости
            if (partChoiceTitle != null) partChoiceTitle.text = LocalizationManager.T("part_found_title");
            pcNewText.text = part.GetTitle() + " (" + RarityInfo.Name(part.rarity) + ")";
            pcNewText.color = RarityInfo.ColorOf(part.rarity);
            pcNewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            pcNewText.verticalOverflow = VerticalWrapMode.Truncate;
            if (pcNewCardBg != null) pcNewCardBg.color = RarityInfo.ColorOf(part.rarity) * 0.85f;

            // Описание новой детали
            //var pcNewDescText = pcNewStatsRoot.transform.parent.Find("desc")?.GetComponent<Text>();
            //if (pcNewDescText != null) pcNewDescText.text = part.GetDesc();

            // Прямое сравнение: собираем объединение характеристик
            // Очищаем старые отдельные списки (оставляем пустыми) и центральную таблицу
            ClearStats(pcNewStatsRoot);
            ClearStats(pcCurStatsRoot);
            // Очищаем сравнение кроме заголовка и обновляем заголовки под текущий язык
            if (comparisonRoot != null)
            {
                for (int i = comparisonRoot.transform.childCount - 1; i >= 0; i--)
                {
                    var child = comparisonRoot.transform.GetChild(i);
                    if (child.name == "header") continue;
                    Destroy(child.gameObject);
                }
                comparisonRows.Clear();
                var hdr = comparisonRoot.transform.Find("header");
                if (hdr != null)
                {
                    var hL = hdr.Find("hLeft")?.GetComponent<Text>();
                    var hM = hdr.Find("hMid")?.GetComponent<Text>();
                    var hR = hdr.Find("hRight")?.GetComponent<Text>();
                    if (hL != null) hL.text = LocalizationManager.T("cmp_new");
                    if (hM != null) hM.text = LocalizationManager.T("cmp_stat");
                    if (hR != null) hR.text = LocalizationManager.T("cmp_current");
                }
            }

            var cur = gm.Player.Parts.Get(part.partType);
            // заголовки уже выставлены выше для новой детали; обновляем текущую
            if (cur != null)
            {
                pcCurrentText.text = cur.GetTitle() + " (" + RarityInfo.Name(cur.rarity) + ")";
                pcCurrentText.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (pcCurCardBg != null) pcCurCardBg.color = RarityInfo.ColorOf(cur.rarity) * 0.85f;
                var pcCurDescText = pcCurStatsRoot.transform.parent.Find("desc")?.GetComponent<Text>();
                if (pcCurDescText != null) pcCurDescText.text = "";
            }
            else
            {
                pcCurrentText.text = LocalizationManager.T("nothing_equipped");
                pcCurrentText.horizontalOverflow = HorizontalWrapMode.Wrap;
                if (pcCurCardBg != null) pcCurCardBg.color = new Color(0.5f, 0.5f, 0.5f, 0.85f);
                var pcCurDescText = pcCurStatsRoot.transform.parent.Find("desc")?.GetComponent<Text>();
                if (pcCurDescText != null) pcCurDescText.text = "";
            }

            // Строим прямое сравнение в центре
            if (comparisonRoot != null)
            {
                var curMap = new Dictionary<StatType, StatMod>();
                if (cur != null) foreach (var m in cur.mods) curMap[m.type] = m;
                var newMap = new Dictionary<StatType, StatMod>();
                foreach (var m in part.mods) newMap[m.type] = m;
                var allTypes = new HashSet<StatType>();
                foreach (var k in curMap.Keys) allTypes.Add(k);
                foreach (var k in newMap.Keys) allTypes.Add(k);
                // сортируем по порядку enum для стабильности
                var sorted = new List<StatType>(allTypes);
                sorted.Sort((a,b) => ((int)a).CompareTo((int)b));

                string FormatVal(StatMod mm)
                {
                    bool asPct = mm.isPercent || mm.type == StatType.Armor || mm.type == StatType.CritChance || mm.type == StatType.CritDamage || mm.type == StatType.XpGain;
                    float shown = asPct ? mm.value * 100f : mm.value;
                    string sign = mm.value >= 0f ? "+" : "-";
                    return sign + Mathf.Abs(shown).ToString("0.##") + (asPct ? "%" : "");
                }

                foreach (var t in sorted)
                {
                    bool hasCur = curMap.TryGetValue(t, out var curM);
                    bool hasNew = newMap.TryGetValue(t, out var newM);
                    float curVal = hasCur ? curM.value : 0f;
                    float newVal = hasNew ? newM.value : 0f;
                    bool isPct = hasNew ? (newM.isPercent || t == StatType.Armor || t == StatType.CritChance || t == StatType.CritDamage || t == StatType.XpGain)
                                        : (hasCur && (curM.isPercent || t == StatType.Armor || t == StatType.CritChance || t == StatType.CritDamage || t == StatType.XpGain));
                    string statName = LocalizationManager.Current switch
                    {
                        LocalizationManager.Lang.En => StatNamesEn.Get(t),
                        LocalizationManager.Lang.Tr => StatNamesTr.Get(t),
                        _ => StatNamesRu.Get(t),
                    };
                    Color dim = new Color(0.55f, 0.60f, 0.58f);
                    string curStr = hasCur ? FormatVal(curM) : "-";
                    string newStr = hasNew ? FormatVal(newM) : "-";
                    Color curCol = hasCur ? new Color(0.75f, 0.78f, 0.75f) : dim;
                    Color newCol = hasNew ? Color.white : dim;

                    // цвет разницы для быстрого восприятия (без ховера): новая лучше — зелёная, хуже — красная с лёгким оттенком
                    if (hasCur && hasNew)
                    {
                        if (newVal > curVal + 0.001f) newCol = new Color(0.45f, 1f, 0.55f);
                        else if (newVal < curVal - 0.001f) newCol = new Color(1f, 0.55f, 0.55f);
                    }
                    else if (!hasCur && hasNew) newCol = new Color(0.55f, 0.85f, 1f);

                    var row = new GameObject("cmp", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                    row.transform.SetParent(comparisonRoot.transform, false);
                    var hLayout = row.GetComponent<HorizontalLayoutGroup>();
                    hLayout.spacing = 8f;
                    hLayout.childAlignment = TextAnchor.MiddleCenter;
                    hLayout.childControlWidth = true;
                    hLayout.childControlHeight = true;
                    hLayout.childForceExpandWidth = false;
                    hLayout.childForceExpandHeight = false;

                    var leftT = MakeDigitsText(row.transform, "left", newStr, 14, newCol);
                    leftT.alignment = TextAnchor.MiddleCenter;
                    leftT.horizontalOverflow = HorizontalWrapMode.Overflow;
                    leftT.verticalOverflow = VerticalWrapMode.Overflow;
                    var leftLe = leftT.gameObject.AddComponent<LayoutElement>();
                    leftLe.preferredWidth = 130f;
                    leftLe.minWidth = 110f;
                    leftT.raycastTarget = false;

                    // стрелки — показывают относительное соотношение для каждой стороны.
                    // Отсутствующая характеристика считается за 0, "+" / "-" есть только в самих значениях.
                    string leftArrow = "→", rightArrow = "→";
                    Color leftArrowCol = new Color(0.5f, 0.55f, 0.52f), rightArrowCol = new Color(0.5f, 0.55f, 0.52f);
                    if (newVal > curVal + 0.001f) { leftArrow = "▲"; leftArrowCol = new Color(0.35f, 1f, 0.45f); rightArrow = "▼"; rightArrowCol = new Color(1f, 0.45f, 0.45f); }
                    else if (newVal < curVal - 0.001f) { leftArrow = "▼"; leftArrowCol = new Color(1f, 0.45f, 0.45f); rightArrow = "▲"; rightArrowCol = new Color(0.35f, 1f, 0.45f); }
                    else { leftArrow = rightArrow = "="; }
                    var arrowT = MakeText(row.transform, "arrow", leftArrow, 14, leftArrowCol);
                    arrowT.alignment = TextAnchor.MiddleCenter;
                    arrowT.gameObject.AddComponent<LayoutElement>().preferredWidth = 24f;
                    arrowT.raycastTarget = false;

                    var nameT = MakeText(row.transform, "name", statName, 13, new Color(0.85f, 0.90f, 0.85f));
                    nameT.alignment = TextAnchor.MiddleCenter;
                    nameT.gameObject.AddComponent<LayoutElement>().preferredWidth = 170f;
                    nameT.raycastTarget = false;

                    var arrow2 = MakeText(row.transform, "arrow2", rightArrow, 14, rightArrowCol);
                    arrow2.alignment = TextAnchor.MiddleCenter;
                    arrow2.gameObject.AddComponent<LayoutElement>().preferredWidth = 24f;
                    arrow2.raycastTarget = false;

                    var rightT = MakeDigitsText(row.transform, "right", curStr, 14, curCol);
                    rightT.alignment = TextAnchor.MiddleCenter;
                    rightT.horizontalOverflow = HorizontalWrapMode.Overflow;
                    rightT.verticalOverflow = VerticalWrapMode.Overflow;
                    var rightLe = rightT.gameObject.AddComponent<LayoutElement>();
                    rightLe.preferredWidth = 130f;
                    rightLe.minWidth = 110f;
                    rightT.raycastTarget = false;

                    comparisonRows.Add(new ComparisonRow { leftVal = leftT, rightVal = rightT, nameTxt = nameT, curVal = curVal, newVal = newVal, isPercent = isPct });
                }
                // если у обеих деталей нет статов (не должно быть) — показать заглушку
                if (sorted.Count == 0)
                {
                    var empty = MakeText(comparisonRoot.transform, "empty", "-", 14, new Color(0.6f, 0.65f, 0.62f));
                    empty.alignment = TextAnchor.MiddleCenter;
                }
            }

            // Бонус за разборку
            var bonusText = pcCurStatsRoot.transform.parent.Find("bonus")?.GetComponent<Text>();
            if (bonusText == null)
            {
                // Создаём текст бонуса под статами
                var bonusGo = new GameObject("bonus", typeof(RectTransform), typeof(Text));
                bonusGo.transform.SetParent(pcCurStatsRoot.transform.parent, false);
                var bonusT = bonusGo.GetComponent<Text>();
                bonusT.font = DefaultFont;
                bonusT.fontSize = 16;
                bonusT.color = new Color(1f, 0.85f, 0.4f);
                bonusT.alignment = TextAnchor.MiddleCenter;
                bonusT.horizontalOverflow = HorizontalWrapMode.Wrap;
                bonusT.raycastTarget = false;
                var bonusRect = bonusGo.GetComponent<RectTransform>();
                bonusRect.anchorMin = bonusRect.anchorMax = bonusRect.pivot = new Vector2(0.5f, 0f);
                bonusRect.anchoredPosition = new Vector2(0f, -90f);
                bonusRect.sizeDelta = new Vector2(280f, 30f);
            }
            var bonusFinalText = pcCurStatsRoot.transform.parent.Find("bonus")?.GetComponent<Text>();
            if (bonusFinalText != null)
                bonusFinalText.text = LocalizationManager.T("scrap_bonus", 5 + gm.Level);

            SetPanel(partChoicePanel, true);
        }

        void ClearStats(GameObject statsRoot)
        {
            for (int i = statsRoot.transform.childCount - 1; i >= 0; i--)
                Destroy(statsRoot.transform.GetChild(i).gameObject);
        }

        void AddStatRow(GameObject statsRoot, StatMod m)
        {
            var row = new GameObject("stat", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(statsRoot.transform, false);
            var hLayout = row.GetComponent<HorizontalLayoutGroup>();
            hLayout.spacing = 4f;
            hLayout.childAlignment = TextAnchor.MiddleCenter;
            hLayout.childControlWidth = true;
            hLayout.childControlHeight = true;
            hLayout.childForceExpandWidth = false;
            hLayout.childForceExpandHeight = false;

            string statName = LocalizationManager.Current switch
            {
                LocalizationManager.Lang.En => StatNamesEn.Get(m.type),
                LocalizationManager.Lang.Tr => StatNamesTr.Get(m.type),
                _ => StatNamesRu.Get(m.type),
            };
            bool asPercent = m.isPercent || m.type == StatType.Armor || m.type == StatType.CritChance || m.type == StatType.CritDamage || m.type == StatType.XpGain;
            float shown = asPercent ? m.value * 100f : m.value;
            string sign = m.value >= 0f ? "+" : "-";
            string num = sign + Mathf.Abs(shown).ToString("0.##") + (asPercent ? "%" : "");

            var nameT = MakeText(row.transform, "name", statName + ":", 16, new Color(0.85f, 0.9f, 0.85f));
            nameT.alignment = TextAnchor.MiddleRight;
            var nameLe = nameT.gameObject.AddComponent<LayoutElement>();
            nameLe.minHeight = 22f;

            var valueT = MakeDigitsText(row.transform, "value", num, 16, Color.white);
            valueT.alignment = TextAnchor.MiddleLeft;
            valueT.horizontalOverflow = HorizontalWrapMode.Overflow;
            valueT.verticalOverflow = VerticalWrapMode.Overflow;
            var valueLe = valueT.gameObject.AddComponent<LayoutElement>();
            valueLe.preferredWidth = 56f;
            valueLe.minWidth = 40f;
            valueLe.minHeight = 22f;
        }

        void AddHoverHighlight(GameObject btnGo, bool isEquip)
        {
            var trigger = btnGo.GetComponent<EventTrigger>();
            if (trigger == null) trigger = btnGo.AddComponent<EventTrigger>();
            var entryEnter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entryEnter.callback.AddListener((e) => SetComparisonHighlight(isEquip, true));
            var entryExit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            entryExit.callback.AddListener((e) => SetComparisonHighlight(isEquip, false));
            trigger.triggers.Add(entryEnter);
            trigger.triggers.Add(entryExit);
        }

        void SetComparisonHighlight(bool isEquip, bool on)
        {
            Color dim = new Color(0.55f, 0.60f, 0.58f);
            Color normalLeft = new Color(0.75f, 0.78f, 0.75f);
            Color normalRight = Color.white;
            Color normalName = new Color(0.85f, 0.90f, 0.85f);
            Color green = new Color(0.35f, 1f, 0.45f);
            Color red = new Color(1f, 0.45f, 0.45f);
            Color highlightName = new Color(1f, 0.95f, 0.55f);
            foreach (var r in comparisonRows)
            {
                if (!on)
                {
                    // слева — новая, справа — текущая (под соответствующими карточками)
                    r.leftVal.color = r.newVal == 0f ? dim : normalRight;
                    r.rightVal.color = r.curVal == 0f ? dim : normalLeft;
                    r.nameTxt.color = normalName;
                    continue;
                }
                if (isEquip)
                {
                    // подсветка новой детали (слева): где новая лучше — зелёным, хуже — красным
                    if (r.newVal > r.curVal + 0.001f) { r.leftVal.color = green; r.rightVal.color = dim; r.nameTxt.color = highlightName; }
                    else if (r.newVal < r.curVal - 0.001f) { r.leftVal.color = red; r.rightVal.color = normalLeft; r.nameTxt.color = highlightName; }
                    else { r.leftVal.color = normalRight; r.rightVal.color = dim; r.nameTxt.color = normalName; }
                    // если стата только у новой — ярко подсветить
                    if (r.curVal == 0f && r.newVal != 0f) { r.leftVal.color = green; r.nameTxt.color = highlightName; }
                }
                else
                {
                    // разборка: подсвечиваем текущую (справа) и бонус
                    if (r.curVal != 0f) { r.rightVal.color = new Color(0.55f, 0.80f, 1f); r.nameTxt.color = highlightName; }
                    else { r.rightVal.color = dim; r.nameTxt.color = normalName; }
                    r.leftVal.color = dim;
                }
            }
            // бонус за разборку
            if (!isEquip && on)
            {
                var bonus = comparisonRoot != null ? comparisonRoot.transform.parent.Find("CurrentPart/bonus")?.GetComponent<Text>() : null;
                if (bonus == null && pcCurStatsRoot != null) bonus = pcCurStatsRoot.transform.parent.Find("bonus")?.GetComponent<Text>();
                if (bonus != null) bonus.color = new Color(1f, 0.90f, 0.45f);
            }
            else if (!isEquip && !on)
            {
                var bonus = comparisonRoot != null ? comparisonRoot.transform.parent.Find("CurrentPart/bonus")?.GetComponent<Text>() : null;
                if (bonus == null && pcCurStatsRoot != null) bonus = pcCurStatsRoot.transform.parent.Find("bonus")?.GetComponent<Text>();
                if (bonus != null) bonus.color = new Color(1f, 0.85f, 0.4f);
            }
        }

        public void HidePartChoice() => SetPanel(partChoicePanel, false);

        public void ShowAdWarning(int seconds)
        {
            if (adWarningRoot == null) return;
            lastAdWarningSeconds = seconds;
            string template = LocalizationManager.T("ad_warning");
            string[] parts = template.Split(new string[]{"{0}"}, System.StringSplitOptions.None);
            string prefix = parts.Length > 0 ? parts[0] : "";
            string suffix = parts.Length > 1 ? parts[1] : "";
            if (adWarningText != null) adWarningText.text = prefix;
            if (adWarningNumber != null) adWarningNumber.text = seconds.ToString();
            if (adWarningSuffix != null) adWarningSuffix.text = suffix;
            if (!adWarningRoot.activeSelf) adWarningRoot.SetActive(true);
        }
        public void HideAdWarning()
        {
            lastAdWarningSeconds = -1;
            if (adWarningRoot != null && adWarningRoot.activeSelf) adWarningRoot.SetActive(false);
        }

        // ================= ТАБЛИЦА ЛИДЕРОВ =================

        void ShowLeaderboard()
        {
            SetPanel(leaderboardPanel, true);
            if (lbTitle != null) lbTitle.text = LocalizationManager.T("leaderboard_title");
            if (loginBtnGo != null) loginBtnGo.GetComponentInChildren<Text>().text = LocalizationManager.T("login_btn");
            if (loginHintGo != null) loginHintGo.GetComponent<Text>().text = LocalizationManager.T("login_hint");
            if (lbCloseBtnText != null) lbCloseBtnText.text = LocalizationManager.T("lb_close");
            lbStatusText.text = LocalizationManager.T("lb_loading");
            for (int i = 0; i < lbRows.Count; i++)
            {
                var rowGo = lbRows[i];
                var nameT = rowGo.transform.Find("name")?.GetComponent<Text>();
                var scoreT = rowGo.transform.Find("score")?.GetComponent<Text>();
                if (nameT != null) nameT.text = "";
                if (scoreT != null) scoreT.text = "";
            }
            if (ProgressSaver.HasRecord)
            {
                if (lbOwnLabel != null) lbOwnLabel.text = LocalizationManager.T("lb_own_best_label");
                lbOwnLine.text = YG2.saves.bestScore.ToString();
            }
            else
            {
                if (lbOwnLabel != null) lbOwnLabel.text = LocalizationManager.T("lb_own_default");
                lbOwnLine.text = "";
            }
            RefreshAuthControls();
            FillBoard(lbRows, lbOwnLine, lbStatusText);
        }

        string OwnDefaultLine() => ProgressSaver.HasRecord
            ? LocalizationManager.T("lb_own_best", YG2.saves.bestScore)
            : LocalizationManager.T("lb_own_default");

        /// <summary>Запрашивает таблицу и заполняет переданные строки и строку игрока.</summary>
        void FillBoard(List<GameObject> rows, Text ownLine, Text status)
        {
            LeaderboardBridge.FetchTop(data =>
            {
                if (this == null) return;
                int count = data != null && data.players != null ? Mathf.Min(rows.Count, data.players.Length) : 0;
                for (int i = 0; i < rows.Count; i++)
                {
                    if (i < count)
                    {
                        var p = data.players[i];
                        string name = string.IsNullOrEmpty(p.name) || p.name == "no data" ? "—" : p.name;
                        var rowGo = rows[i];
                        var nameT = rowGo.transform.Find("name")?.GetComponent<Text>();
                        var scoreT = rowGo.transform.Find("score")?.GetComponent<Text>();
                        if (nameT != null) nameT.text = p.rank + ". " + name;
                        if (scoreT != null) scoreT.text = p.score.ToString();
                    }
                    else
                    {
                        var rowGo = rows[i];
                        var nameT = rowGo.transform.Find("name")?.GetComponent<Text>();
                        var scoreT = rowGo.transform.Find("score")?.GetComponent<Text>();
                        if (nameT != null) nameT.text = "";
                        if (scoreT != null) scoreT.text = "";
                    }
                }
                if (status != null) status.text = count == 0 ? LocalizationManager.T("lb_empty") : "";

                if (ownLine != null)
                {
                    var ownLabel = ownLine.transform.parent.Find("label")?.GetComponent<Text>();
                    if (data != null && data.currentPlayer != null && data.currentPlayer.rank > 0)
                    {
                        if (ownLabel != null) ownLabel.text = $"{LocalizationManager.T("lb_place_label")} #{data.currentPlayer.rank} \u00B7 {LocalizationManager.T("score_label")}";
                        ownLine.text = data.currentPlayer.score.ToString();
                    }
                    else if (ProgressSaver.HasRecord)
                    {
                        if (ownLabel != null) ownLabel.text = LocalizationManager.T("lb_own_best_label");
                        ownLine.text = YG2.saves.bestScore.ToString();
                    }
                    else
                    {
                        if (ownLabel != null) ownLabel.text = LocalizationManager.T("lb_own_default");
                        ownLine.text = "";
                    }
                }
            });
        }

        void RefreshPauseBoard()
        {
            if (pauseLbOwn == null) return;
            for (int i = 0; i < pauseLbRows.Count; i++)
            {
                var rowGo = pauseLbRows[i];
                var nameT = rowGo.transform.Find("name")?.GetComponent<Text>();
                var scoreT = rowGo.transform.Find("score")?.GetComponent<Text>();
                if (nameT != null) nameT.text = "";
                if (scoreT != null) scoreT.text = "";
            }
            var pLabel = pauseLbOwn.transform.parent.Find("label")?.GetComponent<Text>();
            if (pLabel != null) pLabel.text = "";
            pauseLbOwn.text = "";
            FillBoard(pauseLbRows, pauseLbOwn, null);
        }

        void HideLeaderboard() => SetPanel(leaderboardPanel, false);

        void RefreshAuthControls()
        {
            bool auth = YG2.player.auth;
            lastAuthState = auth;
            if (loginBtnGo != null) loginBtnGo.SetActive(!auth);
            if (loginHintGo != null) loginHintGo.SetActive(!auth);
        }

        void RefreshLanguageButtons()
        {
            string label = LocalizationManager.T("language_btn", LocalizationManager.GetNativeName());
            if (startLangBtnText != null) startLangBtnText.text = label;
            if (pauseLangBtnText != null) pauseLangBtnText.text = label;
        }

        /// <summary>Полное обновление всех текстов UI при смене языка.</summary>
        public void RefreshAllTexts()
        {
            // HUD
            if (gm != null)
            {
                timerText.text = LocalizationManager.T("time_format", (int)(gm.RunTime / 60f), (int)(gm.RunTime % 60f));
                if (killsText != null) killsText.text = gm.Kills.ToString();
                if (scoreValueText != null) scoreValueText.text = gm.CurrentScore.ToString();
                if (levelLabelText != null) levelLabelText.text = LocalizationManager.T("level_label");
                if (levelText != null) levelText.text = gm.Level.ToString();
                hpText.text = LocalizationManager.T("hp_format", Mathf.CeilToInt(Mathf.Max(0f, gm.Player.Hp)), Mathf.CeilToInt(gm.Player.MaxHp));
                if (bossNameText != null && gm.CurrentBoss != null)
                    bossNameText.text = gm.CurrentBoss.Data != null ? gm.CurrentBoss.Data.GetDisplayName() : LocalizationManager.T("boss_generic");
            }

            // Обновляем ярлыки уничтоженных/счёта (если панель создана)
            var killsRoot = canvas.transform.Find("KillsScore");
            if (killsRoot != null)
            {
                var killsLabel = killsRoot.Find("label")?.GetComponent<Text>();
                var sepLabel = killsRoot.Find("sep")?.GetComponent<Text>();
                var scoreLabel = killsRoot.Find("scoreLabel")?.GetComponent<Text>();
                if (killsLabel != null) killsLabel.text = LocalizationManager.T("kills_label");
                if (sepLabel != null) sepLabel.text = LocalizationManager.T("score_sep_short");
                if (scoreLabel != null) scoreLabel.text = LocalizationManager.T("score_label");
            }

            if (hudPauseBtnText != null) hudPauseBtnText.text = LocalizationManager.T("pause_btn");
            if (supportBtnText != null) supportBtnText.text = LocalizationManager.T("support_label", "selyutin.ratmir@yandex.ru");
            if (startSupportText != null) startSupportText.text = LocalizationManager.T("support_label", "selyutin.ratmir@yandex.ru");

            // Предупреждение о рекламе — обновить префикс/суффикс при смене языка
            if (adWarningRoot != null && adWarningRoot.activeSelf && lastAdWarningSeconds >= 0)
                ShowAdWarning(lastAdWarningSeconds);

            // Туториал — обновить при смене языка
            if (tutorialPanel != null && tutorialPanel.activeSelf)
            {
                var tTitle = tutorialPanel.transform.Find("title")?.GetComponent<Text>();
                var tText = tutorialPanel.transform.Find("text")?.GetComponent<Text>();
                var tOk = tutorialPanel.transform.Find("ok")?.GetComponentInChildren<Text>();
                if (tTitle != null) tTitle.text = LocalizationManager.T("tutorial_title");
                if (tText != null) tText.text = LocalizationManager.T("tutorial_text");
                if (tOk != null) tOk.text = LocalizationManager.T("tutorial_ok");
            }

            // Слоты деталей — всегда, даже когда пауза скрывает HUD
            RefreshParts();
            // Обновить тексты выбора детали (если есть подобранная деталь, даже когда панель скрыта)
            if (choicePart != null)
            {
                // обновляем заголовки/бонусы без показа панели
                string newTitle = choicePart.GetTitle() + " (" + RarityInfo.Name(choicePart.rarity) + ")";
                if (pcNewText != null) { pcNewText.text = newTitle; pcNewText.color = RarityInfo.ColorOf(choicePart.rarity); }
                var cur = gm != null && gm.Player != null ? gm.Player.Parts.Get(choicePart.partType) : null;
                if (cur != null && pcCurrentText != null) pcCurrentText.text = cur.GetTitle() + " (" + RarityInfo.Name(cur.rarity) + ")";
                else if (pcCurrentText != null) pcCurrentText.text = LocalizationManager.T("nothing_equipped");
                // статы пересоздадутся при следующем ShowPartChoice, а бонус обновим
                var btxt = pcCurStatsRoot != null ? pcCurStatsRoot.transform.parent.Find("bonus")?.GetComponent<Text>() : null;
                if (btxt != null && gm != null) btxt.text = LocalizationManager.T("scrap_bonus", 5 + gm.Level);
                // если панель уже открыта — полностью пересоздать
                if (partChoicePanel != null && partChoicePanel.activeSelf) ShowPartChoice(choicePart);
            }

            // Рекорд на стартовом экране
            if (recordTimeText != null && recordLevelText != null && recordKillsText != null && recordScoreText != null)
            {
                int m = (int)(YG2.saves.bestTime / 60f);
                int s = (int)(YG2.saves.bestTime % 60f);
                recordTimeText.text = m.ToString("00") + ":" + s.ToString("00");
                recordLevelText.text = YG2.saves.bestLevel.ToString();
                recordKillsText.text = YG2.saves.bestKills.ToString();
                recordScoreText.text = YG2.saves.bestScore.ToString();
                // также обновить разделители рекорда (локализованы)
                var recRoot = startPanel != null ? startPanel.transform.Find("record") : null;
                if (recRoot != null)
                {
                    var rLabel = recRoot.Find("label")?.GetComponent<Text>();
                    var rLvlLb = recRoot.Find("levelLabel")?.GetComponent<Text>();
                    var rKillsLb = recRoot.Find("killsLabel")?.GetComponent<Text>();
                    var rScoreLb = recRoot.Find("scoreLabel")?.GetComponent<Text>();
                    if (rLabel != null) rLabel.text = LocalizationManager.T("record_label");
                    if (rLvlLb != null) rLvlLb.text = LocalizationManager.T("level_sep");
                    if (rKillsLb != null) rKillsLb.text = LocalizationManager.T("kills_sep");
                    if (rScoreLb != null) rScoreLb.text = LocalizationManager.T("score_sep");
                }
            }

            // Панели (если открыты)
            if (startPanel != null && startPanel.activeSelf)
            {
                var title = startPanel.transform.Find("title");
                if (title) title.GetComponent<Text>().text = LocalizationManager.T("title");
                var subtitle = startPanel.transform.Find("subtitle");
                if (subtitle) subtitle.GetComponent<Text>().text = LocalizationManager.T("subtitle");
                var playBtn = startPanel.transform.Find("play");
                if (playBtn) playBtn.GetComponentInChildren<Text>().text = LocalizationManager.T("play");
                var hint = startPanel.transform.Find("hint");
                if (hint) hint.GetComponent<Text>().text = LocalizationManager.T(Application.isMobilePlatform ? "hint_mobile" : "hint_desktop");
                var lbBtn = startPanel.transform.Find("leaderboard");
                if (lbBtn) lbBtn.GetComponentInChildren<Text>().text = LocalizationManager.T("leaderboard_btn");
                if (startLangBtnText != null) startLangBtnText.text = LocalizationManager.T("language_btn", LocalizationManager.GetNativeName());
                if (startSupportText != null) startSupportText.text = LocalizationManager.T("support_label", "selyutin.ratmir@yandex.ru");
            }

            if (levelUpPanel != null && levelUpPanel.activeSelf)
            {
                var luTitle = levelUpPanel.transform.Find("title");
                if (luTitle) luTitle.GetComponent<Text>().text = LocalizationManager.T("level_up_title");
                if (rerollBtnText != null) rerollBtnText.text = LocalizationManager.T("reroll_btn", gm.RerollAdProgress + 1, gm.RerollAdCost);
                // пересоздать карточки с новыми переводами
                if (lastLevelUpChoices != null) ShowLevelUp(new List<UpgradeData>(lastLevelUpChoices));
            }

            // Панель выбора детали — обновлять всегда, чтобы после смены языка в паузе следующий показ был на новом языке
            if (partChoiceTitle != null) partChoiceTitle.text = LocalizationManager.T("part_found_title");
            if (equipBtnText != null) equipBtnText.text = LocalizationManager.T("equip_btn");
            if (scrapBtnText != null) scrapBtnText.text = LocalizationManager.T("scrap_btn");
            if (partChoicePanel != null && partChoicePanel.activeSelf && choicePart != null)
            {
                ShowPartChoice(choicePart);
            }

            if (leaderboardPanel != null && leaderboardPanel.activeSelf)
            {
                lbStatusText.text = LocalizationManager.T("lb_loading");
                if (ProgressSaver.HasRecord)
                {
                    if (lbOwnLabel != null) lbOwnLabel.text = LocalizationManager.T("lb_own_best_label");
                    lbOwnLine.text = YG2.saves.bestScore.ToString();
                }
                else
                {
                    if (lbOwnLabel != null) lbOwnLabel.text = LocalizationManager.T("lb_own_default");
                    lbOwnLine.text = "";
                }
                var lbTitle = leaderboardPanel.transform.Find("title");
                if (lbTitle) lbTitle.GetComponent<Text>().text = LocalizationManager.T("leaderboard_title");
                if (loginBtnGo != null) loginBtnGo.GetComponentInChildren<Text>().text = LocalizationManager.T("login_btn");
                if (loginHintGo != null) loginHintGo.GetComponent<Text>().text = LocalizationManager.T("login_hint");
                var lbCloseBtn = leaderboardPanel.transform.Find("close");
                if (lbCloseBtn) lbCloseBtn.GetComponentInChildren<Text>().text = LocalizationManager.T("lb_close");
            }

            if (pausePanel != null && pausePanel.activeSelf)
            {
                var pTitle = pausePanel.transform.Find("title");
                if (pTitle) pTitle.GetComponent<Text>().text = LocalizationManager.T("pause_title");
                var resumeBtn = pausePanel.transform.Find("resume");
                if (resumeBtn) resumeBtn.GetComponentInChildren<Text>().text = LocalizationManager.T("resume_btn");
                var restartBtn = pausePanel.transform.Find("restart");
                if (restartBtn) restartBtn.GetComponentInChildren<Text>().text = LocalizationManager.T("restart_btn");
                var plbTitle = pausePanel.transform.Find("lbTitle");
                if (plbTitle) plbTitle.GetComponent<Text>().text = LocalizationManager.T("pause_lb_title");
                if (supportBtnText != null) supportBtnText.text = LocalizationManager.T("support_label", "selyutin.ratmir@yandex.ru");
                // Обновляем имя босса на полосе здоровья
                if (gm != null && gm.CurrentBoss != null)
                {
                    bossNameText.text = gm.CurrentBoss.Data != null ? gm.CurrentBoss.Data.GetDisplayName() : LocalizationManager.T("boss_generic");
                }
                RefreshPauseBoard();
            }

            if (gameOverPanel != null && gameOverPanel.activeSelf)
            {
                var goTitle = gameOverPanel.transform.Find("title");
                if (goTitle) goTitle.GetComponent<Text>().text = LocalizationManager.T("game_over_title");
                if (goTimeLabel != null) goTimeLabel.text = LocalizationManager.T("go_time");
                if (goKillsLabel != null) goKillsLabel.text = LocalizationManager.T("go_kills");
                if (goLevelLabel != null) goLevelLabel.text = LocalizationManager.T("go_level");
                if (goScoreLabel != null) goScoreLabel.text = LocalizationManager.T("go_score");
                // кнопки находятся в LeftSide/Buttons (revive обновляется в RefreshAdButtons с разделением шрифтов)
                var goAgain = gameOverPanel.transform.Find("LeftSide/Buttons/again");
                if (goAgain) goAgain.GetComponentInChildren<Text>().text = LocalizationManager.T("again_btn");
                // заголовок таблицы справа
                var goLbTitle = gameOverPanel.transform.Find("RightSide/title");
                if (goLbTitle) goLbTitle.GetComponent<Text>().text = LocalizationManager.T("leaderboard_title");
                RefreshAdButtons();
                RefreshGameOverBoard();
            }

            RefreshLanguageButtons();
            if (startMusicLabel != null) startMusicLabel.text = LocalizationManager.T("music_label");
            if (pauseMusicLabel != null) pauseMusicLabel.text = LocalizationManager.T("music_label");
            if (gameOverMusicLabel != null) gameOverMusicLabel.text = LocalizationManager.T("music_label");
        }

        public void ShowGameOver()
        {
            SetPanel(gameOverPanel, true);
            var goTitle = gameOverPanel.transform.Find("title");
            if (goTitle != null) goTitle.GetComponent<Text>().text = LocalizationManager.T("game_over_title");
            if (goTimeLabel != null) goTimeLabel.text = LocalizationManager.T("go_time");
            if (goKillsLabel != null) goKillsLabel.text = LocalizationManager.T("go_kills");
            if (goLevelLabel != null) goLevelLabel.text = LocalizationManager.T("go_level");
            if (goScoreLabel != null) goScoreLabel.text = LocalizationManager.T("go_score");
            if (gameOverTimeValue != null) gameOverTimeValue.text = FormatTime(gm.RunTime);
            if (gameOverKillsValue != null) gameOverKillsValue.text = gm.Kills.ToString();
            if (gameOverLevelValue != null) gameOverLevelValue.text = gm.Level.ToString();
            if (gameOverScoreValue != null) gameOverScoreValue.text = gm.LastRunScore.ToString();
            var goLbTitle = gameOverPanel.transform.Find("RightSide/title");
            if (goLbTitle != null) goLbTitle.GetComponent<Text>().text = LocalizationManager.T("leaderboard_title");
            // revive-кнопка обновляется в RefreshAdButtons ниже с разделением шрифтов
            var goAgain = gameOverPanel.transform.Find("LeftSide/Buttons/again");
            if (goAgain != null) goAgain.GetComponentInChildren<Text>().text = LocalizationManager.T("again_btn");
            
            RefreshAdButtons();
            RefreshGameOverBoard();
        }

        void RefreshGameOverBoard()
        {
            if (gameOverLbOwn == null) return;
            for (int i = 0; i < gameOverLbRows.Count; i++)
            {
                var rowGo = gameOverLbRows[i];
                var nameT = rowGo.transform.Find("name")?.GetComponent<Text>();
                var scoreT = rowGo.transform.Find("score")?.GetComponent<Text>();
                if (nameT != null) nameT.text = "";
                if (scoreT != null) scoreT.text = "";
            }
            var goLabel = gameOverLbOwn.transform.parent.Find("label")?.GetComponent<Text>();
            if (goLabel != null) goLabel.text = "";
            gameOverLbOwn.text = "";
            FillBoard(gameOverLbRows, gameOverLbOwn, null);
        }

        public void ShowToast(string message)
        {
            var img = MakeImage(toastHost, "toast", new Color(0f, 0f, 0f, 0.65f));
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0f);
            r.sizeDelta = new Vector2(380f, 30f);

            // Разбиваем сообщение на текстовые и числовые части, чтобы цифры были Atari
            var hg = img.gameObject.AddComponent<HorizontalLayoutGroup>();
            hg.padding = new RectOffset(8, 8, 0, 0);
            hg.spacing = 0f;
            hg.childAlignment = TextAnchor.MiddleLeft;
            hg.childControlWidth = true;
            hg.childControlHeight = true;
            hg.childForceExpandWidth = false;
            hg.childForceExpandHeight = false;
            var regex = new System.Text.RegularExpressions.Regex(@"[-+]?\d+([.,]\d+)?%?");
            int last = 0;
            foreach (System.Text.RegularExpressions.Match m in regex.Matches(message))
            {
                if (m.Index > last)
                {
                    string pre = message.Substring(last, m.Index - last);
                    var t1 = MakeText(img.transform, "txt", pre, 16, Color.white);
                    t1.alignment = TextAnchor.MiddleLeft;
                    t1.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var le1 = t1.gameObject.AddComponent<LayoutElement>();
                    le1.preferredWidth = t1.preferredWidth;
                }
                string num = m.Value;
                var t2 = MakeDigitsText(img.transform, "num", num, 16, Color.white);
                t2.alignment = TextAnchor.MiddleLeft;
                t2.horizontalOverflow = HorizontalWrapMode.Overflow;
                var le2 = t2.gameObject.AddComponent<LayoutElement>();
                le2.preferredWidth = t2.preferredWidth;
                last = m.Index + m.Length;
            }
            if (last < message.Length)
            {
                string tail = message.Substring(last);
                var t3 = MakeText(img.transform, "txt", tail, 16, Color.white);
                t3.alignment = TextAnchor.MiddleLeft;
                t3.horizontalOverflow = HorizontalWrapMode.Overflow;
                var le3 = t3.gameObject.AddComponent<LayoutElement>();
                le3.preferredWidth = t3.preferredWidth;
            }

            toasts.Add(r);
            if (toasts.Count > 6)
            {
                var oldest = toasts[0];
                toasts.RemoveAt(0);
                Destroy(oldest.gameObject);
            }
            RelayoutToasts();
            StartCoroutine(ToastFade(r));
        }

        void RelayoutToasts()
        {
            for (int i = 0; i < toasts.Count; i++)
                toasts[i].anchoredPosition = new Vector2(0f, i * 34f);
        }

        IEnumerator ToastFade(RectTransform r)
        {
            var cg = r.gameObject.GetComponent<CanvasGroup>();
            if (cg == null) cg = r.gameObject.AddComponent<CanvasGroup>();
            float t = 0f;
            while (t < 2.4f)
            {
                t += Time.unscaledDeltaTime;
                cg.alpha = t > 1.9f ? Mathf.InverseLerp(2.4f, 1.9f, t) : 1f;
                yield return null;
            }
            toasts.Remove(r);
            if (r != null) Destroy(r.gameObject);
            RelayoutToasts();
        }

        // ================= ПОСТРОЕНИЕ =================

        void Build()
        {
            // --- Полоса прочности (слева сверху) ---
            var hpRoot = RectT(canvas.transform, "HpBar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -74f), new Vector2(286f, -48f));
            var hpFillImg = MakeImageOn(hpRoot, "fill", new Color(0.35f, 0.85f, 0.35f, 0.85f));
            Stretch(hpFillImg.rectTransform, 0f, 0f, 0f, 0f);
            hpFill = hpFillImg;
            hpText = MakeDigitsText(hpRoot, "hp", LocalizationManager.T("hp_format", 100, 100), 15, Color.white);
            Stretch(hpText.rectTransform, 0f, 0f, 0f, 0f);
            var hpShadow = hpText.gameObject.AddComponent<Shadow>();
            hpShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            hpShadow.effectDistance = new Vector2(1f, -1f);

            // --- Слоты деталей (вертикально, под полосой прочности; подложка обнимает содержимое) ---
            for (int i = 0; i < 3; i++)
            {
                var rowGo = new GameObject("Part" + i, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
                rowGo.transform.SetParent(canvas.transform, false);
                var row = rowGo.GetComponent<RectTransform>();
                row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 1f);
                row.anchoredPosition = new Vector2(16f, -80f - i * 34f);
                row.sizeDelta = new Vector2(0f, 28f);

                var bg = rowGo.GetComponent<Image>();
                bg.sprite = SpriteAtlas.White;
                bg.color = new Color(0f, 0f, 0f, 0.35f);

                var layout = rowGo.GetComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(2, 6, 2, 2);
                layout.spacing = 5f;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;

                var fitter = rowGo.GetComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

                var icon = MakeImageOn(row, "icon", new Color(1f, 1f, 1f, 0.25f));
                //icon.preserveAspect = true;
                var iconLe = icon.gameObject.AddComponent<LayoutElement>();
                iconLe.preferredWidth = 24f;
                iconLe.preferredHeight = 24f;
                partIcons[i] = icon;

                var label = MakeText(row, "label", "", 13, new Color(0.85f, 0.85f, 0.85f));
                var labelLe = label.gameObject.AddComponent<LayoutElement>();
                labelLe.minHeight = 24f;
                label.alignment = TextAnchor.MiddleLeft;
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                partLabels[i] = label;
            }

            // --- Таймер (сверху в центре) ---
            timerText = MakeDigitsText(canvas.transform, "Timer", LocalizationManager.T("time_format", 0, 0), 34, Color.white);
            Anchor(timerText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(300f, 44f));

            // --- Счётчик уничтоженных и счёт (сверху справа) ---
            var killsRoot = new GameObject("KillsScore", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            killsRoot.transform.SetParent(canvas.transform, false);
            var killsRect = killsRoot.GetComponent<RectTransform>();
            killsRect.anchorMin = killsRect.anchorMax = killsRect.pivot = new Vector2(1f, 1f);
            killsRect.anchoredPosition = new Vector2(-16f, -16f);
            killsRect.sizeDelta = new Vector2(420f, 28f);
            var killsLayout = killsRoot.GetComponent<HorizontalLayoutGroup>();
            killsLayout.spacing = 4f;
            killsLayout.childAlignment = TextAnchor.MiddleRight;
            killsLayout.childControlWidth = true;
            killsLayout.childControlHeight = true;
            killsLayout.childForceExpandWidth = false;
            killsLayout.childForceExpandHeight = false;

            // Ярлык "Уничтожено: " (Bulatov)
            var killsLabel = MakeText(killsRoot.transform, "label", LocalizationManager.T("kills_label"), 19, new Color(0.9f, 0.9f, 0.9f));
            killsLabel.alignment = TextAnchor.MiddleRight;
            var klLe = killsLabel.gameObject.AddComponent<LayoutElement>();
            klLe.minHeight = 28f;

            // Значение уничтоженных (Atari)
            killsText = MakeDigitsText(killsRoot.transform, "value", "0", 19, new Color(0.9f, 0.9f, 0.9f));
            killsText.alignment = TextAnchor.MiddleRight;
            var kvLe = killsText.gameObject.AddComponent<LayoutElement>();
            kvLe.minHeight = 28f;

            // Разделитель "   " (Bulatov)
            var sepLabel = MakeText(killsRoot.transform, "sep", LocalizationManager.T("score_sep_short"), 19, new Color(0.9f, 0.9f, 0.9f));
            sepLabel.alignment = TextAnchor.MiddleRight;
            var slLe = sepLabel.gameObject.AddComponent<LayoutElement>();
            slLe.minHeight = 28f;

            // Ярлык "Счёт: " (Bulatov)
            var scoreLabel = MakeText(killsRoot.transform, "scoreLabel", LocalizationManager.T("score_label"), 19, new Color(0.9f, 0.9f, 0.9f));
            scoreLabel.alignment = TextAnchor.MiddleRight;
            var sclLe = scoreLabel.gameObject.AddComponent<LayoutElement>();
            sclLe.minHeight = 28f;

            // Значение счёта (Atari)
            scoreValueText = MakeDigitsText(killsRoot.transform, "scoreValue", "0", 19, new Color(0.9f, 0.9f, 0.9f));
            scoreValueText.alignment = TextAnchor.MiddleRight;
            var scvLe = scoreValueText.gameObject.AddComponent<LayoutElement>();
            scvLe.minHeight = 28f;

            // запрет переноса строк для счётчика
            killsLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            killsLabel.verticalOverflow = VerticalWrapMode.Overflow;
            killsText.horizontalOverflow = HorizontalWrapMode.Overflow;
            sepLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            scoreLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            scoreValueText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // --- Кнопка паузы (справа сверху, под счётчиком) ---
            var pauseBtnGo = new GameObject("HudPause", typeof(RectTransform), typeof(Image), typeof(Button));
            pauseBtnGo.transform.SetParent(canvas.transform, false);
            var pauseRect = pauseBtnGo.GetComponent<RectTransform>();
            pauseRect.anchorMin = pauseRect.anchorMax = pauseRect.pivot = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-16f, -52f);
            pauseRect.sizeDelta = new Vector2(90f, 32f);
            var pauseImg = pauseBtnGo.GetComponent<Image>();
            pauseImg.sprite = SpriteAtlas.White;
            pauseImg.color = new Color(0f, 0f, 0f, 0.35f);
            pauseImg.raycastTarget = true;
            hudPauseBtn = pauseBtnGo.GetComponent<Button>();
            hudPauseBtn.targetGraphic = pauseImg;
            var c = hudPauseBtn.colors;
            c.highlightedColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);
            c.pressedColor = new Color(0.15f, 0.15f, 0.15f, 0.5f);
            hudPauseBtn.colors = c;
            hudPauseBtnText = MakeText(pauseBtnGo.transform, "label", LocalizationManager.T("pause_btn"), 14, Color.white);
            hudPauseBtnText.alignment = TextAnchor.MiddleCenter;
            Stretch(hudPauseBtnText.rectTransform, 4f, 2f, -4f, -2f);
            hudPauseBtnText.raycastTarget = false;
            hudPauseBtn.onClick.AddListener(() => { if (gm != null && gm.State == RunState.Playing) gm.SetState(RunState.Paused); });

            // --- Полоса опыта (снизу на всю ширину) + уровень ---
            var xpRoot = RectT(canvas.transform, "XpBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 8f + 20f));
            var xpFillImg = MakeImageOn(xpRoot, "fill", new Color(0.25f, 0.75f, 1f, 0.85f));
            Stretch(xpFillImg.rectTransform, 0f, 0f, 0f, 0f);
            xpFill = xpFillImg;

            // --- Уровень (слева снизу) — ярлык (Bulatov) + значение (Atari) ---
            var levelRoot = new GameObject("Level", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            levelRoot.transform.SetParent(canvas.transform, false);
            var levelRect = levelRoot.GetComponent<RectTransform>();
            levelRect.anchorMin = levelRect.anchorMax = levelRect.pivot = new Vector2(0f, 0f);
            levelRect.anchoredPosition = new Vector2(14f, 34f);
            levelRect.sizeDelta = new Vector2(220f, 22f);
            var levelLayout = levelRoot.GetComponent<HorizontalLayoutGroup>();
            levelLayout.spacing = 2f;
            levelLayout.childAlignment = TextAnchor.MiddleLeft;
            levelLayout.childControlWidth = true;
            levelLayout.childControlHeight = true;
            levelLayout.childForceExpandWidth = false;
            levelLayout.childForceExpandHeight = false;
            levelLabelText = MakeText(levelRoot.transform, "label", LocalizationManager.T("level_label"), 17, Color.white);
            levelLabelText.alignment = TextAnchor.MiddleLeft;
            levelLabelText.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
            levelLabelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            levelText = MakeDigitsText(levelRoot.transform, "value", "1", 17, Color.white);
            levelText.alignment = TextAnchor.MiddleLeft;
            levelText.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
            levelText.horizontalOverflow = HorizontalWrapMode.Overflow;

            // --- Кнопка мифической активки (снизу по центру, над опытом) — безопасно
            try
            {
                var mythicGo = new GameObject("MythicActive", typeof(RectTransform), typeof(Image), typeof(Button));
                if (canvas != null) mythicGo.transform.SetParent(canvas.transform, false);
                var mythicRect = mythicGo.GetComponent<RectTransform>();
                Anchor(mythicRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(220f, 48f));
                var mythicImg = mythicGo.GetComponent<Image>();
                mythicImg.sprite = SpriteAtlas.White;
                mythicImg.color = new Color(0.85f, 0.2f, 0.2f, 0.95f);
                mythicBtn = mythicGo.GetComponent<Button>();
                mythicBtn.targetGraphic = mythicImg;
                var mythicText = MakeText(mythicGo.transform, "label", "Q", 18, Color.white);
                mythicBtnText = mythicText;
                Stretch(mythicText.rectTransform, 0f, 0f, 0f, 0f);
                mythicBtnText.alignment = TextAnchor.MiddleCenter;
                var cdGo = new GameObject("Cooldown", typeof(RectTransform), typeof(Image));
                cdGo.transform.SetParent(mythicGo.transform, false);
                var cdImg = cdGo.AddComponent<Image>();
                cdImg.sprite = SpriteAtlas.White;
                cdImg.color = new Color(0f, 0f, 0f, 0.6f);
                cdImg.type = Image.Type.Filled;
                cdImg.fillMethod = Image.FillMethod.Horizontal;
                cdImg.fillOrigin = 0;
                var cdRect = cdGo.GetComponent<RectTransform>();
                cdRect.anchorMin = Vector2.zero;
                cdRect.anchorMax = Vector2.one;
                cdRect.offsetMin = Vector2.zero;
                cdRect.offsetMax = Vector2.zero;
                mythicCooldownFill = cdImg;
                mythicGo.SetActive(false);
                mythicBtn.onClick.AddListener(() => {
                    var mc = FindObjectOfType<TankGame.Player.MythicController>();
                    if (mc != null && mc.CanUseActive) mc.ActivateBarrel();
                    else if (mc != null && gm != null && gm.UI != null) gm.UI.ShowToast(LocalizationManager.T("mythic_cd", Mathf.CeilToInt(mc.CooldownRemaining)));
                });
            }
            catch (System.Exception e) { Debug.LogWarning("[UI] Mythic button build failed: " + e.Message); }

            // --- Полоса босса (сверху в центре, под таймером) ---
            bossBarRoot = RectT(canvas.transform, "BossBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-230f, -120f), new Vector2(230f, -104f)).gameObject;
            var bossFillImg = MakeImageOn(bossBarRoot.transform, "fill", new Color(0.9f, 0.25f, 0.2f));
            Stretch(bossFillImg.rectTransform, 2f, 2f, -2f, -2f);
            bossFill = bossFillImg;
            bossNameText = MakeText(bossBarRoot.transform, "name", LocalizationManager.T("boss_generic"), 15, Color.white);
            Stretch(bossNameText.rectTransform, 0f, 16f, 0f, 36f);
            bossBarRoot.SetActive(false);

            // --- Предупреждение о рекламе 15с (центр, под таймером) — цифра цифровым шрифтом
            adWarningRoot = RectT(canvas.transform, "AdWarning", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-180f, -55f), new Vector2(180f, -25f)).gameObject;
            var adBg = adWarningRoot.AddComponent<Image>();
            adBg.sprite = SpriteAtlas.White;
            adBg.color = new Color(0.95f, 0.75f, 0.2f, 0.92f);
            adBg.raycastTarget = false;
            var adHg = adWarningRoot.AddComponent<HorizontalLayoutGroup>();
            adHg.spacing = 4f;
            adHg.padding = new RectOffset(6, 6, 2, 2);
            adHg.childAlignment = TextAnchor.MiddleCenter;
            adHg.childControlWidth = true;
            adHg.childControlHeight = true;
            adHg.childForceExpandWidth = false;
            adHg.childForceExpandHeight = false;
            adWarningText = MakeText(adWarningRoot.transform, "prefix", "", 16, new Color(0.15f, 0.15f, 0.15f));
            adWarningText.alignment = TextAnchor.MiddleRight;
            adWarningText.fontStyle = FontStyle.Bold;
            var adPrefixLe = adWarningText.gameObject.AddComponent<LayoutElement>();
            adPrefixLe.preferredWidth = 120f;
            adPrefixLe.flexibleWidth = 1f;
            adWarningNumber = MakeDigitsText(adWarningRoot.transform, "number", "15", 18, new Color(0.15f, 0.15f, 0.15f));
            adWarningNumber.alignment = TextAnchor.MiddleCenter;
            adWarningNumber.fontStyle = FontStyle.Bold;
            adWarningNumber.horizontalOverflow = HorizontalWrapMode.Overflow;
            adWarningNumber.verticalOverflow = VerticalWrapMode.Overflow;
            var adNumLe = adWarningNumber.gameObject.AddComponent<LayoutElement>();
            adNumLe.preferredWidth = 56f;
            adNumLe.minWidth = 48f;
            adWarningSuffix = MakeText(adWarningRoot.transform, "suffix", "", 16, new Color(0.15f, 0.15f, 0.15f));
            adWarningSuffix.alignment = TextAnchor.MiddleLeft;
            adWarningSuffix.fontStyle = FontStyle.Bold;
            var adSuffixLe = adWarningSuffix.gameObject.AddComponent<LayoutElement>();
            adSuffixLe.preferredWidth = 40f;
            adSuffixLe.flexibleWidth = 1f;
            adWarningRoot.SetActive(false);

            // --- Тосты (слева снизу) ---
            toastHost = RectT(canvas.transform, "Toasts", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 60f), new Vector2(404f, 280f));

            // --- Стартовая панель ---
            startPanel = BuildOverlayPanel("StartPanel", 0.78f);
            var title = MakeText(startPanel.transform, "title", LocalizationManager.T("title"), 56, Color.white);
            Anchor(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(900f, 90f));
            var subtitle = MakeText(startPanel.transform, "subtitle",
                LocalizationManager.T("subtitle"), 20,
                new Color(0.75f, 0.78f, 0.75f));
            Anchor(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(900f, 60f));
            var playBtn = MakeButtonWithIcon(startPanel.transform, "play", LocalizationManager.T("play"), new Vector2(0f, -30f), new Vector2(320f, 84f), 34, "icon_arrow_start", 26f);
            playBtn.onClick.AddListener(() => gm.StartRun());
            string hintKey = Application.isMobilePlatform ? "hint_mobile" : "hint_desktop";
            var hintT = MakeText(startPanel.transform, "hint", LocalizationManager.T(hintKey), 17, new Color(0.6f, 0.63f, 0.6f));
            Anchor(hintT.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(900f, 40f));

            // Рекордная строка — разбита на части: текст (Bulatov) + цифры (Atari)
            var recordRoot = new GameObject("record", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            recordRoot.transform.SetParent(startPanel.transform, false);
            var recordRect = recordRoot.GetComponent<RectTransform>();
            recordRect.anchorMin = recordRect.anchorMax = recordRect.pivot = new Vector2(0.5f, 0.5f);
            recordRect.anchoredPosition = new Vector2(0f, -165f);
            recordRect.sizeDelta = new Vector2(900f, 36f);
            var recordLayout = recordRoot.GetComponent<HorizontalLayoutGroup>();
            recordLayout.spacing = 2f;
            recordLayout.childAlignment = TextAnchor.MiddleCenter;
            recordLayout.childControlWidth = true;
            recordLayout.childControlHeight = true;
            recordLayout.childForceExpandWidth = false;
            recordLayout.childForceExpandHeight = false;

            // "Рекорд:"
            var recordLabel = MakeText(recordRoot.transform, "label", LocalizationManager.T("record_label"), 19, new Color(1f, 0.85f, 0.4f));
            var rlLe = recordLabel.gameObject.AddComponent<LayoutElement>();
            rlLe.minHeight = 36f;

            // Время (Atari)
            recordTimeText = MakeDigitsText(recordRoot.transform, "time", "00:00", 19, new Color(1f, 0.85f, 0.4f));
            var rtLe = recordTimeText.gameObject.AddComponent<LayoutElement>();
            rtLe.minHeight = 36f;

            // " · уровень "
            var levelLabel = MakeText(recordRoot.transform, "levelLabel", LocalizationManager.T("level_sep"), 19, new Color(1f, 0.85f, 0.4f));
            var llLe = levelLabel.gameObject.AddComponent<LayoutElement>();
            llLe.minHeight = 36f;

            // Уровень (Atari)
            recordLevelText = MakeDigitsText(recordRoot.transform, "level", "0", 19, new Color(1f, 0.85f, 0.4f));
            var rLe = recordLevelText.gameObject.AddComponent<LayoutElement>();
            rLe.minHeight = 36f;

            // " · уничтожено "
            var recKillsLabel = MakeText(recordRoot.transform, "killsLabel", LocalizationManager.T("kills_sep"), 19, new Color(1f, 0.85f, 0.4f));
            var rklLe = recKillsLabel.gameObject.AddComponent<LayoutElement>();
            rklLe.minHeight = 36f;

            // Уничтоженные (Atari)
            recordKillsText = MakeDigitsText(recordRoot.transform, "kills", "0", 19, new Color(1f, 0.85f, 0.4f));
            var rkLe = recordKillsText.gameObject.AddComponent<LayoutElement>();
            rkLe.minHeight = 36f;

            // " · счёт "
            var recScoreLabel = MakeText(recordRoot.transform, "scoreLabel", LocalizationManager.T("score_sep"), 19, new Color(1f, 0.85f, 0.4f));
            var rslLe = recScoreLabel.gameObject.AddComponent<LayoutElement>();
            rslLe.minHeight = 36f;

            // Счёт (Atari)
            recordScoreText = MakeDigitsText(recordRoot.transform, "score", "0", 19, new Color(1f, 0.85f, 0.4f));
            var rsLe = recordScoreText.gameObject.AddComponent<LayoutElement>();
            rsLe.minHeight = 36f;

            // Инициализируем рекордом из сохранений, если есть
            if (YG2.saves != null && YG2.saves.bestTime > 0f)
            {
                int m = (int)(YG2.saves.bestTime / 60f);
                int s = (int)(YG2.saves.bestTime % 60f);
                recordTimeText.text = m.ToString("00") + ":" + s.ToString("00");
                recordLevelText.text = YG2.saves.bestLevel.ToString();
                recordKillsText.text = YG2.saves.bestKills.ToString();
                recordScoreText.text = YG2.saves.bestScore.ToString();
            }

            var lbBtn = MakeButtonWithIcon(startPanel.transform, "leaderboard", LocalizationManager.T("leaderboard_btn"), new Vector2(0f, -215f), new Vector2(380f, 52f), 22, "icon_leaderboard");
            lbBtn.onClick.AddListener(ShowLeaderboard);

            // Кнопка языка на стартовом экране
            startLangBtn = MakeButtonWithIcon(startPanel.transform, "langBtn", LocalizationManager.T("language_btn", LocalizationManager.GetNativeName()), new Vector2(0f, -275f), new Vector2(220f, 44f), 18, "icon_world");
            startLangBtn.onClick.AddListener(() => { LocalizationManager.CycleLanguage(); RefreshAllTexts(); });
            startLangBtnText = startLangBtn.GetComponentInChildren<Text>();

            // Музыка на старте — справа внизу, не перекрывает Уровень
            var startMusic = CreateMusicSlider(startPanel.transform, new Vector2(0f, -320f), new Vector2(420f, 28f));
            startMusicSlider = startMusic.slider;
            startMusicLabel = startMusic.label;
            var startMusicRoot = (RectTransform)startMusicSlider.transform.parent;
            startMusicRoot.anchorMin = startMusicRoot.anchorMax = startMusicRoot.pivot = new Vector2(1f, 0f);
            startMusicRoot.anchoredPosition = new Vector2(-20f, 30f);
            startMusicRoot.sizeDelta = new Vector2(340f, 28f);

            // --- Панель прокачки ---
            levelUpPanel = BuildOverlayPanel("LevelUpPanel", 0.7f);
            var luTitle = MakeText(levelUpPanel.transform, "title", LocalizationManager.T("level_up_title"), 40, Color.white);
            Anchor(luTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(900f, 60f));
            cardsRow = RectT(levelUpPanel.transform, "Cards", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-480f, -210f), new Vector2(480f, 210f));

            // Переброс вариантов за рекламу — выше для широких экранов, цифры отдельным шрифтом
            var rerollBtnGo = new GameObject("reroll", typeof(RectTransform), typeof(Image), typeof(Button));
            rerollBtnGo.transform.SetParent(levelUpPanel.transform, false);
            var rerollRect = rerollBtnGo.GetComponent<RectTransform>();
            Anchor(rerollRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -240f), new Vector2(460f, 56f));
            var rerollImg = rerollBtnGo.GetComponent<Image>();
            rerollImg.sprite = SpriteAtlas.White;
            rerollImg.color = new Color(0.28f, 0.35f, 0.29f, 0.95f);
            var rerollBtn = rerollBtnGo.GetComponent<Button>();
            rerollBtn.targetGraphic = rerollImg;
            var rCb = rerollBtn.colors;
            rCb.highlightedColor = new Color(0.4f, 0.5f, 0.42f, 0.95f);
            rCb.pressedColor = new Color(0.18f, 0.23f, 0.19f, 0.95f);
            rCb.fadeDuration = 0.08f;
            rerollBtn.colors = rCb;
            var rerollHg = rerollBtnGo.AddComponent<HorizontalLayoutGroup>();
            rerollHg.spacing = 4f;
            rerollHg.padding = new RectOffset(4, 4, 4, 4);
            rerollHg.childAlignment = TextAnchor.MiddleCenter;
            rerollHg.childControlWidth = true;
            rerollHg.childControlHeight = true;
            rerollHg.childForceExpandWidth = false;
            rerollHg.childForceExpandHeight = false;
            rerollLabel1 = MakeText(rerollBtnGo.transform, "label1", LocalizationManager.T("reroll_prefix"), 16, Color.white);
            rerollLabel1.alignment = TextAnchor.MiddleRight;
            rerollLabel1.horizontalOverflow = HorizontalWrapMode.Overflow;
            rerollLabel1.verticalOverflow = VerticalWrapMode.Overflow;
            var le1 = rerollLabel1.gameObject.AddComponent<LayoutElement>();
            le1.preferredWidth = 295f;
            le1.flexibleWidth = 0f;
            rerollNum1 = MakeDigitsText(rerollBtnGo.transform, "num1", "1", 16, Color.white);
            rerollNum1.alignment = TextAnchor.MiddleCenter;
            rerollNum1.horizontalOverflow = HorizontalWrapMode.Overflow;
            rerollNum1.verticalOverflow = VerticalWrapMode.Overflow;
            var rl1 = rerollNum1.gameObject.AddComponent<LayoutElement>(); rl1.preferredWidth = 36f; rl1.minWidth = 28f;
            rerollMid = MakeText(rerollBtnGo.transform, "mid", LocalizationManager.T("reroll_mid"), 16, Color.white);
            rerollMid.alignment = TextAnchor.MiddleCenter;
            rerollMid.horizontalOverflow = HorizontalWrapMode.Overflow;
            rerollMid.gameObject.AddComponent<LayoutElement>().preferredWidth = 28f;
            rerollNum2 = MakeDigitsText(rerollBtnGo.transform, "num2", "1", 16, Color.white);
            rerollNum2.alignment = TextAnchor.MiddleLeft;
            rerollNum2.horizontalOverflow = HorizontalWrapMode.Overflow;
            rerollNum2.verticalOverflow = VerticalWrapMode.Overflow;
            var rl2 = rerollNum2.gameObject.AddComponent<LayoutElement>(); rl2.preferredWidth = 36f; rl2.minWidth = 28f;
            rerollBtn.onClick.AddListener(() => gm.TryReroll());
            rerollBtnText = rerollLabel1; // для совместимости

            // --- Панель выбора детали (установить / разобрать) ---
            partChoicePanel = BuildOverlayPanel("PartChoicePanel", 0.75f);
            partChoiceTitle = MakeText(partChoicePanel.transform, "title", LocalizationManager.T("part_found_title"), 38, Color.white);
            Anchor(partChoiceTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(900f, 60f));

            // Новая деталь — карточка как при прокачке: фон по редкости + внутренняя подложка + перенос слов
            var pcNewRoot = new GameObject("NewPart", typeof(RectTransform), typeof(VerticalLayoutGroup));
            pcNewRoot.transform.SetParent(partChoicePanel.transform, false);
            var pcNewRect = pcNewRoot.GetComponent<RectTransform>();
            pcNewRect.anchorMin = pcNewRect.anchorMax = pcNewRect.pivot = new Vector2(0.5f, 0.5f);
            pcNewRect.anchoredPosition = new Vector2(-160f, 20f);
            pcNewRect.sizeDelta = new Vector2(300f, 200f);
            var pcNewLayout = pcNewRoot.GetComponent<VerticalLayoutGroup>();
            pcNewLayout.spacing = 6f;
            pcNewLayout.childAlignment = TextAnchor.UpperCenter;
            pcNewLayout.childControlWidth = true;
            pcNewLayout.childControlHeight = true;
            pcNewLayout.childForceExpandWidth = false;
            pcNewLayout.childForceExpandHeight = false;
            var pcNewTitle = MakeText(pcNewRoot.transform, "title", "", 20, Color.white);
            pcNewTitle.alignment = TextAnchor.UpperCenter;
            pcNewTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            pcNewTitle.verticalOverflow = VerticalWrapMode.Overflow;
            pcNewTitle.resizeTextForBestFit = false;
            var tLe = pcNewTitle.gameObject.AddComponent<LayoutElement>();
            tLe.minHeight = 28f;
            tLe.preferredHeight = 60f;
            tLe.flexibleHeight = 0f;

            var pcNewDesc = MakeText(pcNewRoot.transform, "desc", "", 14, new Color(0.8f, 0.85f, 0.8f));
            pcNewDesc.alignment = TextAnchor.UpperCenter;
            pcNewDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            pcNewDesc.verticalOverflow = VerticalWrapMode.Truncate;
            var dLe = pcNewDesc.gameObject.AddComponent<LayoutElement>();
            dLe.minHeight = 20f;
            dLe.preferredHeight = 28f;

            // Статы новой детали — контейнер для строк
            var pcNewStatsRoot = new GameObject("Stats", typeof(RectTransform), typeof(VerticalLayoutGroup));
            pcNewStatsRoot.transform.SetParent(pcNewRoot.transform, false);
            var pcNewStatsRect = pcNewStatsRoot.GetComponent<RectTransform>();
            pcNewStatsRect.anchorMin = pcNewStatsRect.anchorMax = pcNewStatsRect.pivot = new Vector2(0.5f, 0f);
            pcNewStatsRect.anchoredPosition = Vector2.zero;
            pcNewStatsRect.sizeDelta = new Vector2(0f, 80f);
            var pcNewStatsLayout = pcNewStatsRoot.GetComponent<VerticalLayoutGroup>();
            pcNewStatsLayout.spacing = 4f;
            pcNewStatsLayout.childAlignment = TextAnchor.UpperCenter;
            pcNewStatsLayout.childControlWidth = true;
            pcNewStatsLayout.childControlHeight = true;
            pcNewStatsLayout.childForceExpandWidth = false;
            pcNewStatsLayout.childForceExpandHeight = false;

            // Текущая деталь — аналогично
            var pcCurRoot = new GameObject("CurrentPart", typeof(RectTransform), typeof(VerticalLayoutGroup));
            pcCurRoot.transform.SetParent(partChoicePanel.transform, false);
            var pcCurRect = pcCurRoot.GetComponent<RectTransform>();
            pcCurRect.anchorMin = pcCurRect.anchorMax = pcCurRect.pivot = new Vector2(0.5f, 0.5f);
            pcCurRect.anchoredPosition = new Vector2(160f, 20f);
            pcCurRect.sizeDelta = new Vector2(300f, 200f);
            var pcCurLayout = pcCurRoot.GetComponent<VerticalLayoutGroup>();
            pcCurLayout.spacing = 6f;
            pcCurLayout.childAlignment = TextAnchor.UpperCenter;
            pcCurLayout.childControlWidth = true;
            pcCurLayout.childControlHeight = true;
            pcCurLayout.childForceExpandWidth = false;
            pcCurLayout.childForceExpandHeight = false;

            var pcCurTitle = MakeText(pcCurRoot.transform, "title", LocalizationManager.T("current_equipped", ""), 16, new Color(0.75f, 0.78f, 0.75f));
            pcCurTitle.alignment = TextAnchor.UpperCenter;
            pcCurTitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            pcCurTitle.verticalOverflow = VerticalWrapMode.Overflow;
            var ctLe = pcCurTitle.gameObject.AddComponent<LayoutElement>();
            ctLe.minHeight = 32f;
            ctLe.preferredHeight = 60f;
            ctLe.flexibleHeight = 0f;

            var pcCurDesc = MakeText(pcCurRoot.transform, "desc", "", 14, new Color(0.7f, 0.75f, 0.7f));
            pcCurDesc.alignment = TextAnchor.UpperCenter;
            pcCurDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            pcCurDesc.verticalOverflow = VerticalWrapMode.Truncate;
            var cdLe = pcCurDesc.gameObject.AddComponent<LayoutElement>();
            cdLe.minHeight = 20f;
            cdLe.preferredHeight = 28f;

            var pcCurStatsRoot = new GameObject("Stats", typeof(RectTransform), typeof(VerticalLayoutGroup));
            pcCurStatsRoot.transform.SetParent(pcCurRoot.transform, false);
            var pcCurStatsRect = pcCurStatsRoot.GetComponent<RectTransform>();
            pcCurStatsRect.anchorMin = pcCurStatsRect.anchorMax = pcCurStatsRect.pivot = new Vector2(0.5f, 0f);
            pcCurStatsRect.anchoredPosition = Vector2.zero;
            pcCurStatsRect.sizeDelta = new Vector2(0f, 80f);
            var pcCurStatsLayout = pcCurStatsRoot.GetComponent<VerticalLayoutGroup>();
            pcCurStatsLayout.spacing = 4f;
            pcCurStatsLayout.childAlignment = TextAnchor.UpperCenter;
            pcCurStatsLayout.childControlWidth = true;
            pcCurStatsLayout.childControlHeight = true;
            pcCurStatsLayout.childForceExpandWidth = false;
            pcCurStatsLayout.childForceExpandHeight = false;

            // Ссылки на текстовые элементы для обновления
            pcNewText = pcNewTitle;
            pcCurrentText = pcCurTitle;
            this.pcNewStatsRoot = pcNewStatsRoot;
            this.pcCurStatsRoot = pcCurStatsRoot;

            // Центральная таблица сравнения — прямое сравнение характеристик (между карточками и кнопками)
            comparisonRoot = new GameObject("Comparison", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            comparisonRoot.transform.SetParent(partChoicePanel.transform, false);
            var cmpRect = comparisonRoot.GetComponent<RectTransform>();
            cmpRect.anchorMin = cmpRect.anchorMax = cmpRect.pivot = new Vector2(0.5f, 0.5f);
            cmpRect.anchoredPosition = new Vector2(0f, -80f);
            cmpRect.sizeDelta = new Vector2(640f, 0f);
            var cmpLayout = comparisonRoot.GetComponent<VerticalLayoutGroup>();
            cmpLayout.spacing = 3f;
            cmpLayout.childAlignment = TextAnchor.MiddleCenter;
            cmpLayout.childControlWidth = true;
            cmpLayout.childControlHeight = true;
            cmpLayout.childForceExpandWidth = false;
            cmpLayout.childForceExpandHeight = false;
            var cmpFitter = comparisonRoot.GetComponent<ContentSizeFitter>();
            cmpFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            cmpFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            // Заголовок таблицы — 5 колонок как в строках (для выравнивания)
            var cmpHeader = new GameObject("header", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            cmpHeader.transform.SetParent(comparisonRoot.transform, false);
            var cmpHeaderLayout = cmpHeader.GetComponent<HorizontalLayoutGroup>();
            cmpHeaderLayout.spacing = 8f;
            cmpHeaderLayout.childAlignment = TextAnchor.MiddleCenter;
            cmpHeaderLayout.childControlWidth = true;
            cmpHeaderLayout.childControlHeight = true;
            cmpHeaderLayout.childForceExpandWidth = false;
            cmpHeaderLayout.childForceExpandHeight = false;
            var hLeft = MakeText(cmpHeader.transform, "hLeft", LocalizationManager.T("cmp_new"), 12, new Color(0.6f, 0.65f, 0.62f));
            hLeft.alignment = TextAnchor.MiddleCenter; var hLeftLe = hLeft.gameObject.AddComponent<LayoutElement>(); hLeftLe.preferredWidth = 130f; hLeftLe.minWidth = 110f;
            var hArrowL = MakeText(cmpHeader.transform, "hArrowL", "", 12, new Color(0.6f, 0.65f, 0.62f));
            hArrowL.alignment = TextAnchor.MiddleCenter; hArrowL.gameObject.AddComponent<LayoutElement>().preferredWidth = 24f;
            var hMid = MakeText(cmpHeader.transform, "hMid", LocalizationManager.T("cmp_stat"), 12, new Color(0.6f, 0.65f, 0.62f));
            hMid.alignment = TextAnchor.MiddleCenter; hMid.gameObject.AddComponent<LayoutElement>().preferredWidth = 170f;
            var hArrowR = MakeText(cmpHeader.transform, "hArrowR", "", 12, new Color(0.6f, 0.65f, 0.62f));
            hArrowR.alignment = TextAnchor.MiddleCenter; hArrowR.gameObject.AddComponent<LayoutElement>().preferredWidth = 24f;
            var hRight = MakeText(cmpHeader.transform, "hRight", LocalizationManager.T("cmp_current"), 12, new Color(0.6f, 0.65f, 0.62f));
            hRight.alignment = TextAnchor.MiddleCenter; var hRightLe = hRight.gameObject.AddComponent<LayoutElement>(); hRightLe.preferredWidth = 130f; hRightLe.minWidth = 110f;

            var equipBtn = MakeButton(partChoicePanel.transform, "equip", LocalizationManager.T("equip_btn"), new Vector2(-180f, -230f), new Vector2(320f, 70f), 26);
            equipBtn.onClick.AddListener(() => gm.ConfirmPartChoice(true));
            equipBtnText = equipBtn.GetComponentInChildren<Text>();

            var scrapBtn = MakeButton(partChoicePanel.transform, "scrap", LocalizationManager.T("scrap_btn"), new Vector2(180f, -230f), new Vector2(320f, 70f), 26);
            scrapBtn.onClick.AddListener(() => gm.ConfirmPartChoice(false));
            scrapBtnText = scrapBtn.GetComponentInChildren<Text>();

            // Подсветка при наведении на кнопки — показываем какие характеристики затронет выбор
            AddHoverHighlight(equipBtn.gameObject, true);
            AddHoverHighlight(scrapBtn.gameObject, false);

            // --- Панель таблицы лидеров ---
            leaderboardPanel = BuildOverlayPanel("LeaderboardPanel", 0.85f);
            lbTitle = MakeText(leaderboardPanel.transform, "title", LocalizationManager.T("leaderboard_title"), 36, Color.white);
            Anchor(lbTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(900f, 56f));

            loginBtnGo = MakeButton(leaderboardPanel.transform, "login", LocalizationManager.T("login_btn"), new Vector2(0f, 195f), new Vector2(520f, 52f), 21).gameObject;
            loginBtnGo.GetComponent<Button>().onClick.AddListener(() => YG2.OpenAuthDialog());
            loginHintGo = MakeText(leaderboardPanel.transform, "loginHint",
                LocalizationManager.T("login_hint"), 15,
                new Color(0.65f, 0.68f, 0.65f)).gameObject;
            Anchor(loginHintGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(860f, 26f));

            lbStatusText = MakeText(leaderboardPanel.transform, "status", LocalizationManager.T("lb_loading"), 19, new Color(0.7f, 0.73f, 0.7f));
            Anchor(lbStatusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(860f, 34f));

            for (int i = 0; i < 10; i++)
            {
                var rowGo = new GameObject("row" + i, typeof(RectTransform), typeof(HorizontalLayoutGroup));
                rowGo.transform.SetParent(leaderboardPanel.transform, false);
                var rowRect = rowGo.GetComponent<RectTransform>();
                rowRect.anchorMin = rowRect.anchorMax = rowRect.pivot = new Vector2(0.5f, 0.5f);
                rowRect.anchoredPosition = new Vector2(0f, 80f - i * 34f);
                rowRect.sizeDelta = new Vector2(820f, 30f);
                var hLayout = rowGo.GetComponent<HorizontalLayoutGroup>();
                hLayout.spacing = 8f;
                hLayout.childAlignment = TextAnchor.MiddleCenter;
                hLayout.childControlWidth = true;
                hLayout.childControlHeight = true;
                hLayout.childForceExpandWidth = false;
                hLayout.childForceExpandHeight = false;

                // Ранг + имя (Bulatov)
                var nameT = MakeText(rowGo.transform, "name", "", 20, i == 0 ? new Color(1f, 0.85f, 0.4f) : Color.white);
                var nameLe = nameT.gameObject.AddComponent<LayoutElement>();
                nameLe.minHeight = 30f;
                nameT.alignment = TextAnchor.MiddleLeft;

                // Счёт (Atari)
                var scoreT = MakeDigitsText(rowGo.transform, "score", "", 20, i == 0 ? new Color(1f, 0.85f, 0.4f) : Color.white);
                var scoreLe = scoreT.gameObject.AddComponent<LayoutElement>();
                scoreLe.minHeight = 30f;
                scoreT.alignment = TextAnchor.MiddleRight;

                lbRows.Add(rowGo);
            }

            // "Мой лучший счёт" — раздельно ярлык (Bulatov) + значение (Atari)
            var lbOwnRoot = new GameObject("ownLine", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            lbOwnRoot.transform.SetParent(leaderboardPanel.transform, false);
            var lbOwnRect = lbOwnRoot.GetComponent<RectTransform>();
            lbOwnRect.anchorMin = lbOwnRect.anchorMax = lbOwnRect.pivot = new Vector2(0.5f, 0.5f);
            lbOwnRect.anchoredPosition = new Vector2(0f, -270f);
            lbOwnRect.sizeDelta = new Vector2(860f, 30f);
            var lbOwnLayout = lbOwnRoot.GetComponent<HorizontalLayoutGroup>();
            lbOwnLayout.spacing = 4f;
            lbOwnLayout.childAlignment = TextAnchor.MiddleCenter;
            lbOwnLayout.childControlWidth = true;
            lbOwnLayout.childControlHeight = true;
            lbOwnLayout.childForceExpandWidth = false;
            lbOwnLayout.childForceExpandHeight = false;
            lbOwnLabel = MakeText(lbOwnRoot.transform, "label", "", 20, new Color(0.5f, 0.8f, 1f));
            lbOwnLabel.alignment = TextAnchor.MiddleRight;
            lbOwnLabel.gameObject.AddComponent<LayoutElement>().minHeight = 30f;
            lbOwnLine = MakeDigitsText(lbOwnRoot.transform, "value", "", 20, new Color(0.5f, 0.8f, 1f));
            lbOwnLine.alignment = TextAnchor.MiddleLeft;
            lbOwnLine.gameObject.AddComponent<LayoutElement>().minHeight = 30f;

            var lbCloseBtn = MakeButton(leaderboardPanel.transform, "close", LocalizationManager.T("lb_close"), new Vector2(0f, -285f), new Vector2(300f, 52f), 24);
            lbCloseBtn.onClick.AddListener(HideLeaderboard);
            lbCloseBtnText = lbCloseBtn.GetComponentInChildren<Text>();

            // --- Панель паузы (кнопки слева, таблица лидеров справа) ---
            pausePanel = BuildOverlayPanel("PausePanel", 0.7f);
            var pTitle = MakeText(pausePanel.transform, "title", LocalizationManager.T("pause_title"), 46, Color.white);
            Anchor(pTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-320f, 140f), new Vector2(500f, 70f));
            var resumeBtn = MakeButtonWithIcon(pausePanel.transform, "resume", LocalizationManager.T("resume_btn"), new Vector2(-320f, 40f), new Vector2(300f, 70f), 26, "icon_arrow_start");
            resumeBtn.onClick.AddListener(() => gm.Resume());
            var restartBtn = MakeButtonWithIcon(pausePanel.transform, "restart", LocalizationManager.T("restart_btn"), new Vector2(-320f, -50f), new Vector2(300f, 70f), 26, "icon_arrow_restart");
            restartBtn.onClick.AddListener(() => gm.RestartRun());

            var plbTitle = MakeText(pausePanel.transform, "lbTitle", LocalizationManager.T("pause_lb_title"), 26, Color.white);
            Anchor(plbTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(310f, 150f), new Vector2(560f, 40f));
            for (int i = 0; i < 6; i++)
            {
                var rowGo = new GameObject("plbRow" + i, typeof(RectTransform), typeof(HorizontalLayoutGroup));
                rowGo.transform.SetParent(pausePanel.transform, false);
                var rowRect = rowGo.GetComponent<RectTransform>();
                rowRect.anchorMin = rowRect.anchorMax = rowRect.pivot = new Vector2(0.5f, 0.5f);
                rowRect.anchoredPosition = new Vector2(310f, 100f - i * 34f);
                rowRect.sizeDelta = new Vector2(560f, 28f);
                var hLayout = rowGo.GetComponent<HorizontalLayoutGroup>();
                hLayout.spacing = 6f;
                hLayout.childAlignment = TextAnchor.MiddleCenter;
                hLayout.childControlWidth = true;
                hLayout.childControlHeight = true;
                hLayout.childForceExpandWidth = false;
                hLayout.childForceExpandHeight = false;

                // Ранг + имя (Bulatov)
                var nameT = MakeText(rowGo.transform, "name", "", 18, i == 0 ? new Color(1f, 0.85f, 0.4f) : Color.white);
                var nameLe = nameT.gameObject.AddComponent<LayoutElement>();
                nameLe.minHeight = 28f;
                nameT.alignment = TextAnchor.MiddleLeft;

                // Счёт (Atari)
                var scoreT = MakeDigitsText(rowGo.transform, "score", "", 18, i == 0 ? new Color(1f, 0.85f, 0.4f) : Color.white);
                var scoreLe = scoreT.gameObject.AddComponent<LayoutElement>();
                scoreLe.minHeight = 28f;
                scoreT.alignment = TextAnchor.MiddleRight;

                pauseLbRows.Add(rowGo);
            }
            var pauseOwnRoot = new GameObject("plbOwnLine", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            pauseOwnRoot.transform.SetParent(pausePanel.transform, false);
            var pauseOwnRect = pauseOwnRoot.GetComponent<RectTransform>();
            pauseOwnRect.anchorMin = pauseOwnRect.anchorMax = pauseOwnRect.pivot = new Vector2(0.5f, 0.5f);
            pauseOwnRect.anchoredPosition = new Vector2(310f, -120f);
            pauseOwnRect.sizeDelta = new Vector2(560f, 30f);
            var pauseOwnLayout = pauseOwnRoot.GetComponent<HorizontalLayoutGroup>();
            pauseOwnLayout.spacing = 4f;
            pauseOwnLayout.childAlignment = TextAnchor.MiddleCenter;
            pauseOwnLayout.childControlWidth = true;
            pauseOwnLayout.childControlHeight = true;
            pauseOwnLayout.childForceExpandWidth = false;
            pauseOwnLayout.childForceExpandHeight = false;
            pauseOwnLabel = MakeText(pauseOwnRoot.transform, "label", "", 19, new Color(0.5f, 0.8f, 1f));
            pauseOwnLabel.alignment = TextAnchor.MiddleRight;
            pauseOwnLabel.gameObject.AddComponent<LayoutElement>().minHeight = 30f;
            pauseLbOwn = MakeDigitsText(pauseOwnRoot.transform, "value", "", 19, new Color(0.5f, 0.8f, 1f));
            pauseLbOwn.alignment = TextAnchor.MiddleLeft;
            pauseLbOwn.gameObject.AddComponent<LayoutElement>().minHeight = 30f;

            // Кнопка языка на панели паузы
            pauseLangBtn = MakeButtonWithIcon(pausePanel.transform, "langBtn", LocalizationManager.T("language_btn", LocalizationManager.GetNativeName()), new Vector2(-320f, -140f), new Vector2(300f, 52f), 20, "icon_world");
            pauseLangBtn.onClick.AddListener(() => { LocalizationManager.CycleLanguage(); RefreshAllTexts(); });
            pauseLangBtnText = pauseLangBtn.GetComponentInChildren<Text>();

            // Музыка в паузе
            var pauseMusic = CreateMusicSlider(pausePanel.transform, new Vector2(-320f, -195f), new Vector2(300f, 28f));
            pauseMusicSlider = pauseMusic.slider;
            pauseMusicLabel = pauseMusic.label;

            // Поддержка 6.1 — email для обратной связи
            var supportBtn = MakeButton(pausePanel.transform, "supportBtn", LocalizationManager.T("support_label", "selyutin.ratmir@yandex.ru"), new Vector2(-320f, -235f), new Vector2(300f, 36f), 14);
            supportBtn.onClick.AddListener(() => { GUIUtility.systemCopyBuffer = "selyutin.ratmir@yandex.ru"; ShowToast(LocalizationManager.T("support_copied", "selyutin.ratmir@yandex.ru")); });
            var supportText = supportBtn.GetComponentInChildren<Text>();
            if (supportText != null) { supportText.color = new Color(0.65f, 0.75f, 0.85f); supportText.horizontalOverflow = HorizontalWrapMode.Overflow; }
            supportBtnText = supportText;

            // Дублируем почту на стартовом экране для видимости в черновике (6.1)
            var startSupport = MakeText(startPanel.transform, "support", LocalizationManager.T("support_label", "selyutin.ratmir@yandex.ru"), 13, new Color(0.55f, 0.60f, 0.58f));
            Anchor(startSupport.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -310f), new Vector2(600f, 20f));
            startSupportText = startSupport;

            // --- Панель поражения (левая часть — статы/кнопки, правая — таблица лидеров) ---
            gameOverPanel = BuildOverlayPanel("GameOverPanel", 0.8f);

            // Заголовок по центру сверху
            var goTitle = MakeText(gameOverPanel.transform, "title", LocalizationManager.T("game_over_title"), 48, new Color(1f, 0.4f, 0.35f));
            Anchor(goTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(900f, 70f));

            // Левая часть: статы и кнопки
            var leftRoot = new GameObject("LeftSide", typeof(RectTransform));
            leftRoot.transform.SetParent(gameOverPanel.transform, false);
            var leftRect = leftRoot.GetComponent<RectTransform>();
            leftRect.anchorMin = new Vector2(0f, 0.5f);
            leftRect.anchorMax = new Vector2(0.5f, 0.5f);
            leftRect.pivot = new Vector2(0.5f, 0.5f);
            leftRect.anchoredPosition = new Vector2(-80f, -20f);
            leftRect.sizeDelta = new Vector2(620f, 380f);

            // Статы — вертикально: каждая строка отдельно (ярлык Bulatov + значение Atari)
            var statsRoot = new GameObject("Stats", typeof(RectTransform), typeof(VerticalLayoutGroup));
            statsRoot.transform.SetParent(leftRoot.transform, false);
            var statsRootRect = statsRoot.GetComponent<RectTransform>();
            statsRootRect.anchorMin = statsRootRect.anchorMax = statsRootRect.pivot = new Vector2(0.5f, 1f);
            statsRootRect.anchoredPosition = new Vector2(0f, 0f);
            statsRootRect.sizeDelta = new Vector2(460f, 160f);
            var statsLayout = statsRoot.GetComponent<VerticalLayoutGroup>();
            statsLayout.spacing = 6f;
            statsLayout.childAlignment = TextAnchor.UpperCenter;
            statsLayout.childControlWidth = true;
            statsLayout.childControlHeight = true;
            statsLayout.childForceExpandWidth = false;
            statsLayout.childForceExpandHeight = false;

            GameObject MakeStatRow(string name, string labelKey, string initialValue, out Text labelOut, out Text valueOut)
            {
                var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
                row.transform.SetParent(statsRoot.transform, false);
                var h = row.GetComponent<HorizontalLayoutGroup>();
                h.spacing = 6f;
                h.childAlignment = TextAnchor.MiddleCenter;
                h.childControlWidth = true;
                h.childControlHeight = true;
                h.childForceExpandWidth = false;
                h.childForceExpandHeight = false;
                labelOut = MakeText(row.transform, "label", LocalizationManager.T(labelKey), 22, Color.white);
                labelOut.alignment = TextAnchor.MiddleRight;
                labelOut.gameObject.AddComponent<LayoutElement>().minHeight = 28f;
                labelOut.horizontalOverflow = HorizontalWrapMode.Overflow;
                valueOut = MakeDigitsText(row.transform, "value", initialValue, 22, Color.white);
                valueOut.alignment = TextAnchor.MiddleLeft;
                valueOut.gameObject.AddComponent<LayoutElement>().minHeight = 28f;
                valueOut.horizontalOverflow = HorizontalWrapMode.Overflow;
                return row;
            }

            var timeRow = MakeStatRow("time", "go_time", "00:00", out var timeLabel, out var timeValue);
            goTimeLabel = timeLabel; gameOverTimeValue = timeValue;
            var killsRow = MakeStatRow("kills", "go_kills", "0", out var kLabel, out var kValue);
            goKillsLabel = kLabel; gameOverKillsValue = kValue;
            var levelRow = MakeStatRow("level", "go_level", "0", out var lLabel, out var lValue);
            goLevelLabel = lLabel; gameOverLevelValue = lValue;
            var scoreRow = MakeStatRow("score", "go_score", "0", out var sLabel, out var sValue);
            goScoreLabel = sLabel; gameOverScoreValue = sValue;

            // Кнопки под статами — без LayoutGroup, позиционируем вручную (подняты выше)
            var btnsRoot = new GameObject("Buttons", typeof(RectTransform));
            btnsRoot.transform.SetParent(leftRoot.transform, false);
            var btnsRect = btnsRoot.GetComponent<RectTransform>();
            btnsRect.anchorMin = btnsRect.anchorMax = btnsRect.pivot = new Vector2(0.5f, 0f);
            btnsRect.anchoredPosition = new Vector2(0f, -90f);
            btnsRect.sizeDelta = new Vector2(380f, 140f);

            // Кнопка возрождения (сверху) — цифры отдельным цифровым шрифтом, как у переброса
            var reviveBtnGo = new GameObject("revive", typeof(RectTransform), typeof(Image), typeof(Button));
            reviveBtnGo.transform.SetParent(btnsRoot.transform, false);
            var reviveRect = reviveBtnGo.GetComponent<RectTransform>();
            Anchor(reviveRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(380f, 56f));
            var reviveImg = reviveBtnGo.GetComponent<Image>();
            reviveImg.sprite = SpriteAtlas.White;
            reviveImg.color = new Color(0.28f, 0.35f, 0.29f, 0.95f);
            var reviveBtn = reviveBtnGo.GetComponent<Button>();
            reviveBtn.targetGraphic = reviveImg;
            var reviveCb = reviveBtn.colors;
            reviveCb.highlightedColor = new Color(0.4f, 0.5f, 0.42f, 0.95f);
            reviveCb.pressedColor = new Color(0.18f, 0.23f, 0.19f, 0.95f);
            reviveCb.fadeDuration = 0.08f;
            reviveBtn.colors = reviveCb;
            var reviveHg = reviveBtnGo.AddComponent<HorizontalLayoutGroup>();
            reviveHg.spacing = 4f;
            reviveHg.padding = new RectOffset(4, 4, 4, 4);
            reviveHg.childAlignment = TextAnchor.MiddleCenter;
            reviveHg.childControlWidth = true;
            reviveHg.childControlHeight = true;
            reviveHg.childForceExpandWidth = false;
            reviveHg.childForceExpandHeight = false;
            reviveLabel1 = MakeText(reviveBtnGo.transform, "label1", LocalizationManager.T("revive_prefix"), 18, Color.white);
            reviveLabel1.alignment = TextAnchor.MiddleRight;
            reviveLabel1.horizontalOverflow = HorizontalWrapMode.Overflow;
            reviveLabel1.verticalOverflow = VerticalWrapMode.Overflow;
            var reviveLe1 = reviveLabel1.gameObject.AddComponent<LayoutElement>();
            reviveLe1.preferredWidth = 210f;
            reviveLe1.flexibleWidth = 1f;
            reviveNum1 = MakeDigitsText(reviveBtnGo.transform, "num1", "1", 18, Color.white);
            reviveNum1.alignment = TextAnchor.MiddleCenter;
            reviveNum1.horizontalOverflow = HorizontalWrapMode.Overflow;
            reviveNum1.verticalOverflow = VerticalWrapMode.Overflow;
            var reviveRl1 = reviveNum1.gameObject.AddComponent<LayoutElement>(); reviveRl1.preferredWidth = 30f; reviveRl1.minWidth = 24f;
            reviveMid = MakeText(reviveBtnGo.transform, "mid", LocalizationManager.T("revive_mid"), 18, Color.white);
            reviveMid.alignment = TextAnchor.MiddleCenter;
            reviveMid.horizontalOverflow = HorizontalWrapMode.Overflow;
            reviveMid.verticalOverflow = VerticalWrapMode.Overflow;
            var reviveMl = reviveMid.gameObject.AddComponent<LayoutElement>(); reviveMl.preferredWidth = 36f;
            reviveNum2 = MakeDigitsText(reviveBtnGo.transform, "num2", "1", 18, Color.white);
            reviveNum2.alignment = TextAnchor.MiddleLeft;
            reviveNum2.horizontalOverflow = HorizontalWrapMode.Overflow;
            reviveNum2.verticalOverflow = VerticalWrapMode.Overflow;
            var reviveRl2 = reviveNum2.gameObject.AddComponent<LayoutElement>(); reviveRl2.preferredWidth = 30f; reviveRl2.minWidth = 24f;
            reviveBtn.onClick.AddListener(() => gm.TryRevive());
            reviveBtnText = reviveLabel1; // для совместимости

            // Кнопка заново (снизу)
            var againBtn = MakeButtonWithIcon(btnsRoot.transform, "again", LocalizationManager.T("again_btn"), new Vector2(0f, -30f), new Vector2(380f, 56f), 24, "icon_arrow_restart");
            againBtn.onClick.AddListener(() => gm.RestartRun());

            // Музыка на экране смерти — справа внизу
            var goMusic = CreateMusicSlider(gameOverPanel.transform, new Vector2(0f, 0f), new Vector2(380f, 28f));
            gameOverMusicSlider = goMusic.slider;
            gameOverMusicLabel = goMusic.label;
            var goMusicRoot = (RectTransform)goMusic.slider.transform.parent;
            goMusicRoot.anchorMin = goMusicRoot.anchorMax = goMusicRoot.pivot = new Vector2(1f, 0f);
            goMusicRoot.anchoredPosition = new Vector2(-20f, 30f);
            goMusicRoot.sizeDelta = new Vector2(340f, 28f);

            // Правая часть: таблица лидеров
            var rightRoot = new GameObject("RightSide", typeof(RectTransform));
            rightRoot.transform.SetParent(gameOverPanel.transform, false);
            var rightRect = rightRoot.GetComponent<RectTransform>();
            rightRect.anchorMin = new Vector2(0.5f, 0.5f);
            rightRect.anchorMax = new Vector2(1f, 0.5f);
            rightRect.pivot = new Vector2(0.5f, 0.5f);
            rightRect.anchoredPosition = new Vector2(100f, -20f);
            rightRect.sizeDelta = new Vector2(400f, 350f);

            var goLbTitle = MakeText(rightRoot.transform, "title", LocalizationManager.T("leaderboard_title"), 26, Color.white);
            Anchor(goLbTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(380f, 36f));

            // 6 строк топ-лидеров
            for (int i = 0; i < 6; i++)
            {
                var rowGo = new GameObject("goLbRow" + i, typeof(RectTransform), typeof(HorizontalLayoutGroup));
                rowGo.transform.SetParent(rightRoot.transform, false);
                var rowRect = rowGo.GetComponent<RectTransform>();
                rowRect.anchorMin = rowRect.anchorMax = rowRect.pivot = new Vector2(0.5f, 1f);
                rowRect.anchoredPosition = new Vector2(0f, -50f - i * 30f);
                rowRect.sizeDelta = new Vector2(380f, 26f);
                var hLayout = rowGo.GetComponent<HorizontalLayoutGroup>();
                hLayout.spacing = 6f;
                hLayout.childAlignment = TextAnchor.MiddleCenter;
                hLayout.childControlWidth = true;
                hLayout.childControlHeight = true;
                hLayout.childForceExpandWidth = false;
                hLayout.childForceExpandHeight = false;

                var nameT = MakeText(rowGo.transform, "name", "", 16, i == 0 ? new Color(1f, 0.85f, 0.4f) : Color.white);
                nameT.alignment = TextAnchor.MiddleLeft;
                var scoreT = MakeDigitsText(rowGo.transform, "score", "", 16, i == 0 ? new Color(1f, 0.85f, 0.4f) : Color.white);
                scoreT.alignment = TextAnchor.MiddleRight;
                gameOverLbRows.Add(rowGo);
            }

            var goOwnRoot = new GameObject("plbOwnLine", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            goOwnRoot.transform.SetParent(rightRoot.transform, false);
            var goOwnRect = goOwnRoot.GetComponent<RectTransform>();
            goOwnRect.anchorMin = goOwnRect.anchorMax = goOwnRect.pivot = new Vector2(0.5f, 0f);
            goOwnRect.anchoredPosition = new Vector2(0f, -250f);
            goOwnRect.sizeDelta = new Vector2(380f, 24f);
            var goOwnLayout = goOwnRoot.GetComponent<HorizontalLayoutGroup>();
            goOwnLayout.spacing = 4f;
            goOwnLayout.childAlignment = TextAnchor.MiddleCenter;
            goOwnLayout.childControlWidth = true;
            goOwnLayout.childControlHeight = true;
            goOwnLayout.childForceExpandWidth = false;
            goOwnLayout.childForceExpandHeight = false;
            gameOverOwnLabel = MakeText(goOwnRoot.transform, "label", "", 16, new Color(0.5f, 0.8f, 1f));
            gameOverOwnLabel.alignment = TextAnchor.MiddleRight;
            gameOverOwnLabel.gameObject.AddComponent<LayoutElement>().minHeight = 24f;
            gameOverLbOwn = MakeDigitsText(goOwnRoot.transform, "value", "", 16, new Color(0.5f, 0.8f, 1f));
            gameOverLbOwn.alignment = TextAnchor.MiddleLeft;
            gameOverLbOwn.gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            // --- Туториал 6.8 — показывается при первом запуске ---
            tutorialPanel = BuildOverlayPanel("TutorialPanel", 0.85f);
            // Клик по фону тоже закрывает туториал (запасной вариант если кнопка не сработает)
            var bgBtn = tutorialPanel.AddComponent<Button>();
            bgBtn.targetGraphic = tutorialPanel.GetComponent<Image>();
            bgBtn.onClick.AddListener(() => { SetPanel(tutorialPanel, false); PlayerPrefs.SetInt("tutorialShown", 1); PlayerPrefs.Save(); });
            var tutTitle = MakeText(tutorialPanel.transform, "title", LocalizationManager.T("tutorial_title"), 32, Color.white);
            Anchor(tutTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(800f, 50f));
            var tutText = MakeText(tutorialPanel.transform, "text", LocalizationManager.T("tutorial_text"), 18, new Color(0.85f, 0.90f, 0.85f));
            tutText.alignment = TextAnchor.UpperLeft;
            tutText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tutText.raycastTarget = false;
            Anchor(tutText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(700f, 160f));
            // Кнопка крупнее, чтобы легче попасть на мобильных
            var tutBtn = MakeButton(tutorialPanel.transform, "ok", LocalizationManager.T("tutorial_ok"), new Vector2(0f, -120f), new Vector2(320f, 80f), 24);
            tutBtn.onClick.AddListener(() => { SetPanel(tutorialPanel, false); PlayerPrefs.SetInt("tutorialShown", 1); PlayerPrefs.Save(); });

            HideAllPanels();
        }

        GameObject BuildOverlayPanel(string name, float alpha)
        {
            var r = RectT(canvas.transform, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = SpriteAtlas.White;
            img.color = new Color(0f, 0f, 0f, alpha);
            r.gameObject.SetActive(false);
            return r.gameObject;
        }

        // ================= ХЕЛПЕРЫ UI =================

        static RectTransform RectT(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = aMin;
            r.anchorMax = aMax;
            r.offsetMin = oMin;
            r.offsetMax = oMax;
            return r;
        }

        /// <summary>Точечная привязка: якорь-пивот в одной точке, размер и смещение от неё.</summary>
        static void Anchor(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = pivot;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        static Image MakeImageOn(Transform parent, string name, Color color)
        {
            var rectParent = parent as RectTransform;
            if (rectParent == null) rectParent = parent.GetComponent<RectTransform>();
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(rectParent, false);
            var img = go.GetComponent<Image>();
            img.sprite = SpriteAtlas.White;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        static Image MakeImage(Transform parent, string name, Color color)
            => MakeImageOn(parent as RectTransform ?? parent.GetComponent<RectTransform>(), name, color);

        static Text MakeText(Transform parent, string name, string txt, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = DefaultFont;
            t.text = txt;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Text MakeDigitsText(Transform parent, string name, string txt, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = DigitsFont;
            t.text = txt;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        static Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            Anchor(r, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

            var img = go.GetComponent<Image>();
            img.sprite = SpriteAtlas.White;
            img.color = new Color(0.28f, 0.35f, 0.29f, 0.95f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.highlightedColor = new Color(0.4f, 0.5f, 0.42f, 0.95f);
            cb.pressedColor = new Color(0.18f, 0.23f, 0.19f, 0.95f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            var t = MakeText(go.transform, "label", label, fontSize, Color.white);
            Stretch(t.rectTransform, 0f, 0f, 0f, 0f);
            return btn;
        }

        static Button MakeButtonWithIcon(Transform parent, string name, string label, Vector2 pos, Vector2 size, int fontSize, string iconName, float iconSize = 22f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            Anchor(r, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = go.GetComponent<Image>();
            img.sprite = SpriteAtlas.White;
            img.color = new Color(0.28f, 0.35f, 0.29f, 0.95f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.highlightedColor = new Color(0.4f, 0.5f, 0.42f, 0.95f);
            cb.pressedColor = new Color(0.18f, 0.23f, 0.19f, 0.95f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            var hg = go.AddComponent<HorizontalLayoutGroup>();
            hg.spacing = 8f;
            hg.padding = new RectOffset(12, 12, 4, 4);
            hg.childAlignment = TextAnchor.MiddleCenter;
            hg.childControlWidth = true;
            hg.childControlHeight = true;
            hg.childForceExpandWidth = false;
            hg.childForceExpandHeight = false;
            if (!string.IsNullOrEmpty(iconName))
            {
                var iconGo = new GameObject("icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(go.transform, false);
                var ii = iconGo.GetComponent<Image>();
                var sp = SpriteAtlas.Get(iconName);
                ii.sprite = sp != null ? sp : SpriteAtlas.White;
                ii.preserveAspect = true;
                var ile = iconGo.AddComponent<LayoutElement>();
                ile.preferredWidth = iconSize;
                ile.preferredHeight = iconSize;
            }
            var t = MakeText(go.transform, "label", label, fontSize, Color.white);
            t.alignment = TextAnchor.MiddleCenter;
            var tle = t.gameObject.AddComponent<LayoutElement>();
            tle.flexibleWidth = 1f;
            return btn;
        }

        string GetVolumeIconName(float v)
        {
            if (v <= 0.001f) return "icon_sound_off";
            if (v < 0.33f) return "icon_sound_low";
            if (v < 0.66f) return "icon_sound_mid";
            return "icon_sound_high";
        }
        void UpdateMusicIcons(float v)
        {
            string iconName = GetVolumeIconName(v);
            Sprite sp = SpriteAtlas.Get(iconName);
            if (sp != null)
            {
                if (startMusicIcon != null) startMusicIcon.sprite = sp;
                if (pauseMusicIcon != null) pauseMusicIcon.sprite = sp;
                if (gameOverMusicIcon != null) gameOverMusicIcon.sprite = sp;
            }
        }

        // Музыкальный слайдер: иконка громкости + ярлык (Bulatov) + Slider (фон/заливка/ручка)
        (Slider slider, Text label) CreateMusicSlider(Transform parent, Vector2 pos, Vector2 size)
        {
            var root = new GameObject("Music", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            root.transform.SetParent(parent, false);
            var rt = root.GetComponent<RectTransform>();
            Anchor(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var hg = root.GetComponent<HorizontalLayoutGroup>();
            hg.spacing = 8f;
            hg.childAlignment = TextAnchor.MiddleCenter;
            hg.childControlWidth = true;
            hg.childControlHeight = true;
            hg.childForceExpandWidth = false;
            hg.childForceExpandHeight = false;

            // Иконка громкости (динамическая)
            var iconGo = new GameObject("icon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(root.transform, false);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = SpriteAtlas.Get(GetVolumeIconName(MusicManager.Instance != null ? MusicManager.Instance.Volume : 0.1f)) ?? SpriteAtlas.White;
            iconImg.preserveAspect = true;
            var iconLe = iconGo.AddComponent<LayoutElement>();
            iconLe.preferredWidth = 22f;
            iconLe.preferredHeight = 22f;
            // сохраним ссылку по родителю позже
            if (parent.name == "StartPanel") startMusicIcon = iconImg;
            else if (parent.name == "PausePanel") pauseMusicIcon = iconImg;
            else if (parent.name == "GameOverPanel" || parent.name == "LeftSide") gameOverMusicIcon = iconImg;
            // fallback: определим по количеству уже созданных
            if (startMusicIcon == null && parent.Find("Music") == root.transform) { } // placeholder

            var label = MakeText(root.transform, "musicLabel", LocalizationManager.T("music_label"), 16, new Color(0.85f, 0.85f, 0.85f));
            label.alignment = TextAnchor.MiddleRight;
            var le1 = label.gameObject.AddComponent<LayoutElement>();
            le1.preferredWidth = 90f;
            le1.minHeight = 22f;

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
            sliderGo.transform.SetParent(root.transform, false);
            var srt = sliderGo.GetComponent<RectTransform>();
            srt.sizeDelta = new Vector2(220f, 18f);
            var sLe = sliderGo.AddComponent<LayoutElement>();
            sLe.preferredWidth = 220f;
            sLe.minHeight = 18f;
            var bgImg = sliderGo.GetComponent<Image>();
            bgImg.sprite = SpriteAtlas.White;
            bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = MusicManager.Instance != null ? MusicManager.Instance.Volume : 0.1f;
            slider.transition = Selectable.Transition.None;

            // Background handled by Image above
            // Fill Area
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(5f, 0f);
            faRt.offsetMax = new Vector2(-5f, 0f);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = SpriteAtlas.White;
            fillImg.color = new Color(0.35f, 0.85f, 0.35f, 0.9f);
            slider.fillRect = fillRt;

            // Handle
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            var haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(5f, 0f);
            haRt.offsetMax = new Vector2(-5f, 0f);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(14f, 18f);
            var hImg = handle.GetComponent<Image>();
            hImg.sprite = SpriteAtlas.White;
            hImg.color = Color.white;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;

            slider.onValueChanged.AddListener(OnMusicSliderChanged);
            return (slider, label);
        }

        bool isSyncingMusic;
        void OnMusicSliderChanged(float v)
        {
            if (isSyncingMusic) return;
            MusicManager.Instance?.SetVolume(v);
            SyncMusicSliders(v);
            UpdateMusicIcons(v);
        }
        void SyncMusicSliders(float v)
        {
            isSyncingMusic = true;
            if (startMusicSlider != null) startMusicSlider.value = v;
            if (pauseMusicSlider != null) pauseMusicSlider.value = v;
            if (gameOverMusicSlider != null) gameOverMusicSlider.value = v;
            isSyncingMusic = false;
            UpdateMusicIcons(v);
        }

        /// <summary>Растянуть на весь родителя с отступами (left, bottom, right, top).</summary>
        static void Stretch(RectTransform r, float left, float bottom, float right, float top)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(right, top);
        }

        void HideAllPanels()
        {
            SetPanel(startPanel, false);
            SetPanel(levelUpPanel, false);
            SetPanel(partChoicePanel, false);
            SetPanel(pausePanel, false);
            SetPanel(gameOverPanel, false);
            SetPanel(leaderboardPanel, false);
            SetPanel(tutorialPanel, false);
        }

        static void SetPanel(GameObject panel, bool on)
        {
            if (panel != null && panel.activeSelf != on) panel.SetActive(on);
        }

        static string FormatTime(float seconds)
        {
            int m = (int)(seconds / 60f);
            int s = (int)(seconds % 60f);
            return m.ToString("00") + ":" + s.ToString("00");
        }
    }
}
