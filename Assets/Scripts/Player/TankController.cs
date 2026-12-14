using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TankGame.Combat;
using TankGame.Core;
using TankGame.Data;
using TankGame.Enemies;
using TankGame.UI;
using TankGame.World;

namespace TankGame.Player
{
    /// <summary>Танк игрока: движение корпусом, поворот башни, автострельба, получение урона.</summary>
    public class TankController : MonoBehaviour
    {
        SpriteRenderer tracksSr;
        Sprite tracksA, tracksB;
        float trackAnimTimer;
        bool trackFrame;
        const float TrackFrameInterval = 0.12f; // скорость переключения кадров гусениц
        public RunStats Stats { get; private set; }
        public PlayerParts Parts { get; private set; }

        public float Hp { get; private set; }
        public float MaxHp => Stats.Get(StatType.MaxHp);
        public bool IsDead { get; private set; }

        public event System.Action<float, float> HpChanged;
        public event System.Action Died;

        SpriteRenderer hullSr, turretSr, barrelSr;
        Transform turretPivot;
        readonly Vector3 muzzleLocal = new Vector3(0f, 0.36f, 0f);

        float fireCooldown;
        float prevMaxHp;
        float nextDamageAllowed;
        MythicController mythic;
        bool isMoving;

        const float ContactInvuln = 0.35f;
        static Camera mainCam;

        public static TankController Create()
        {
            var go = new GameObject("PlayerTank");
            var tank = go.AddComponent<TankController>();
            tank.Build();
            return tank;
        }

        void Build()
        {
            transform.localScale = new Vector3(2f, 2f, 1f);

            Stats = new RunStats();
            Parts = new PlayerParts(Stats);
            Stats.Changed += OnStatsChanged;
            Parts.Changed += ApplyPartVisuals;
            mythic = gameObject.AddComponent<MythicController>();
            mythic.Init(Stats, Parts);

            tracksSr = gameObject.AddComponent<SpriteRenderer>();
            tracksSr.sprite = SpriteAtlas.Get("tracks_a");
            tracksSr.color = Color.white;
            tracksSr.sortingOrder = 9;
            tracksA = tracksSr.sprite;
            tracksB = SpriteAtlas.Get("tracks_b");

            var hullGo = new GameObject("Hull");
            hullGo.transform.SetParent(transform, false);
            hullSr = hullGo.AddComponent<SpriteRenderer>();
            hullSr.sprite = SpriteAtlas.Get("hull");
            hullSr.sortingOrder = 10;

            var turretGo = new GameObject("Turret");
            turretGo.transform.SetParent(transform, false);
            turretGo.transform.localScale = new Vector3(1f / 1.5f, 1f / 1.5f, 1f);
            turretSr = turretGo.AddComponent<SpriteRenderer>();
            turretSr.sprite = SpriteAtlas.Get("turret");
            turretSr.sortingOrder = 13;
            turretPivot = turretGo.transform;

            var barrelGo = new GameObject("Barrel");
            barrelGo.transform.SetParent(turretGo.transform, false);
            barrelGo.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            barrelSr = barrelGo.AddComponent<SpriteRenderer>();
            barrelSr.sprite = SpriteAtlas.Get("barrel");
            barrelSr.sortingOrder = 12;

            Parts.InstallStarterParts(
                PartsCatalog.FindStarter(PartType.Hull),
                PartsCatalog.FindStarter(PartType.Turret),
                PartsCatalog.FindStarter(PartType.Barrel));

            prevMaxHp = MaxHp;
            Hp = MaxHp;
            HpChanged?.Invoke(Hp, MaxHp);
        }

        void Update()
        {
            if (IsDead || GameManager.Instance == null) return;
            if (GameManager.Instance.State != RunState.Playing) return;

            Move();
            Aim();
            Fire();
            Regen();
        }

        void Move()
        {
            Vector2 input = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
            }
            if (VirtualJoystick.IsActive)
                input = VirtualJoystick.Vector;
            input = Vector2.ClampMagnitude(input, 1f);
            transform.position += (Vector3)(input * Stats.Get(StatType.MoveSpeed) * Time.deltaTime);

            // Граница карты 400x400 (центр 0,0) — не даём выехать за пределы
            const float MAP_BOUND = 198f; // 200 - запас под радиус танка и камеру
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x, -MAP_BOUND, MAP_BOUND);
            pos.y = Mathf.Clamp(pos.y, -MAP_BOUND, MAP_BOUND);
            transform.position = pos;

            if (TreeField.Instance != null)
                TreeField.Instance.PushOut(transform, 0.9f);
            if (RockField.Instance != null)
                RockField.Instance.PushOut(transform, 0.9f);

            isMoving = input.sqrMagnitude > 0.01f;

            // Анимация гусениц: при езде чередуем два кадра
            if (isMoving)
            {
                trackAnimTimer += Time.deltaTime;
                if (trackAnimTimer >= TrackFrameInterval)
                {
                    trackAnimTimer = 0f;
                    trackFrame = !trackFrame;
                    tracksSr.sprite = trackFrame ? tracksB : tracksA;
                }
            }
            else if (trackFrame || trackAnimTimer > 0f)
            {
                // остановились — вернуть первый кадр
                trackAnimTimer = 0f;
                trackFrame = false;
                tracksSr.sprite = tracksA;
            }

            if (isMoving)
            {
                // спрайты нарисованы «носом вверх»
                float target = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.Euler(0f, 0f, target), 480f * Time.deltaTime);
            }
            // мифическая крепость — урон при столкновении (копия списка во избежание Collection was modified)
            if (mythic != null && mythic.IsFortressContactActive)
            {
                foreach (var e in GameManager.Instance.Enemies.ToArray())
                {
                    if (e == null || !e.IsAlive) continue;
                    if ((e.transform.position - transform.position).sqrMagnitude < 1.6f)
                        e.TakeDamage(Stats.Get(StatType.Damage));
                }
            }
        }

        void Aim()
        {
            float targetAngle;
            bool useMouse = !Application.isMobilePlatform && Mouse.current != null;

            if (useMouse)
            {
                Vector2 mp = Mouse.current.position.ReadValue();
                if (mainCam == null) mainCam = Camera.main;
                Vector3 world = mainCam.ScreenToWorldPoint(new Vector3(mp.x, mp.y, -mainCam.transform.position.z));
                Vector2 dir = world - turretPivot.position;
                targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            }
            else
            {
                // мобильные: автоприцел на ближайшего врага
                Enemy nearest = FindNearestEnemy();
                Vector2 dir = nearest != null
                    ? (Vector2)(nearest.transform.position - turretPivot.position)
                    : turretPivot.up;
                targetAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            }

            float limited = Mathf.MoveTowardsAngle(
                turretPivot.eulerAngles.z, targetAngle, Stats.Get(StatType.TurnSpeed) * Time.deltaTime);
            turretPivot.rotation = Quaternion.Euler(0f, 0f, limited);
        }

        Enemy FindNearestEnemy()
        {
            Enemy best = null;
            float bestSq = float.MaxValue;
            var list = GameManager.Instance.Enemies;
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (e == null || !e.IsAlive) continue;
                float sq = ((Vector2)(e.transform.position - transform.position)).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = e; }
            }
            return best;
        }

        void Fire()
        {
            fireCooldown -= Time.deltaTime;
            if (fireCooldown > 0f) return;
            fireCooldown = 1f / Mathf.Max(0.1f, Stats.Get(StatType.FireRate));

            int count = Mathf.Max(1, Stats.GetInt(StatType.Projectiles));
            const float spreadStep = 10f;
            float baseAngle = turretPivot.eulerAngles.z;
            Vector3 muzzle = turretPivot.TransformPoint(muzzleLocal);
            bool crit = Random.value < Stats.Get(StatType.CritChance);
            float dmg = Stats.Get(StatType.Damage) * (crit ? 1f + Stats.Get(StatType.CritDamage) : 1f);
            // мифическая лёгкая основа — в движении +250%
            if (mythic != null && mythic.IsLightMovingBonusActive && isMoving) dmg *= 3.5f;
            int pierce = Stats.GetInt(StatType.Pierce);
            float speed = Stats.Get(StatType.ProjectileSpeed);
            float blast = Stats.Get(StatType.BlastRadius);
            float scaleMult = 1f;
            if (mythic != null && mythic.IsStandardBarrelBuffActive) scaleMult = 4f;

            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * spreadStep;
                float a = (baseAngle + offset) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
                Projectile.Spawn(muzzle, dir * speed, dmg, crit, pierce, blast, scaleMult);
            }
            // мифическая стандартная башня — второй ствол назад
            if (mythic != null && mythic.ShouldFireBackward)
            {
                float aBack = (baseAngle + 180f) * Mathf.Deg2Rad;
                Vector2 dirBack = new Vector2(-Mathf.Sin(aBack), Mathf.Cos(aBack));
                Vector3 muzzleBack = turretPivot.TransformPoint(new Vector3(0f, -0.3f, 0f));
                Projectile.Spawn(muzzleBack, dirBack * speed, dmg, crit, pierce, blast, scaleMult);
            }
        }

        void Regen()
        {
            float regen = Stats.Get(StatType.Regen);
            if (regen > 0f && Hp < MaxHp)
            {
                Hp = Mathf.Min(MaxHp, Hp + regen * Time.deltaTime);
                HpChanged?.Invoke(Hp, MaxHp);
            }
        }

        void OnStatsChanged()
        {
            if (MaxHp > prevMaxHp) Hp += MaxHp - prevMaxHp; // рост максимума лечит
            else if (Hp > MaxHp) Hp = MaxHp;
            prevMaxHp = MaxHp;
            HpChanged?.Invoke(Hp, MaxHp);
        }

        /// <summary>Лечение (аптечка). Возвращает фактически восстановленное количество.</summary>
        public float Heal(float amount)
        {
            float before = Hp;
            Hp = Mathf.Min(MaxHp, Hp + amount);
            if (!Mathf.Approximately(Hp, before)) HpChanged?.Invoke(Hp, MaxHp);
            return Hp - before;
        }

        public void ApplyPartVisuals()
        {
            if (Parts.Hull != null)
            {
                hullSr.color = Parts.Hull.tint;
                hullSr.sprite = GetPartSprite(Parts.Hull.iconName, hullSr.sprite);
            }
            if (Parts.Turret != null)
            {
                turretSr.color = Parts.Turret.tint;
                turretSr.sprite = GetPartSprite(Parts.Turret.iconName, turretSr.sprite);
            }
            if (Parts.Barrel != null)
            {
                barrelSr.color = Parts.Barrel.tint;
                barrelSr.sprite = GetPartSprite(Parts.Barrel.iconName, barrelSr.sprite);
            }
            tracksSr.color = Color.white;
        }

        // Возвращает спрайт по имени иконки детали; если не найден — оставляет запасной.
        Sprite GetPartSprite(string iconName, Sprite fallback)
        {
            if (string.IsNullOrEmpty(iconName)) return fallback;
            Sprite sp = SpriteAtlas.Get(iconName);
            return sp != null ? sp : fallback;
        }

        public void TakeDamage(float raw)
        {
            if (IsDead || Time.realtimeSinceStartup < nextDamageAllowed) return;
            nextDamageAllowed = Time.realtimeSinceStartup + ContactInvuln;

            float armor = Mathf.Clamp(Stats.Get(StatType.Armor), 0f, 0.8f);
            Hp -= raw * (1f - armor);
            HpChanged?.Invoke(Hp, MaxHp);
            StartCoroutine(HitFlash());
            if (Hp <= 0f) Die();
        }

        IEnumerator HitFlash()
        {
            hullSr.color = new Color(1f, 0.35f, 0.3f);
            turretSr.color = new Color(1f, 0.35f, 0.3f);
            barrelSr.color = new Color(1f, 0.35f, 0.3f);
            tracksSr.color = new Color(1f, 0.35f, 0.3f);
            yield return null;
            ApplyPartVisuals();
        }

        void Die()
        {
            IsDead = true;
            Died?.Invoke();
            gameObject.SetActive(false);
            GameManager.Instance.ReportPlayerDeath();
        }

        /// <summary>Возрождение за рекламу: вернуть танк в строй с долей прочности и неуязвимостью.</summary>
        public void Revive(float hpFraction, float invulnSeconds)
        {
            IsDead = false;
            gameObject.SetActive(true);
            prevMaxHp = MaxHp;
            Hp = MaxHp * hpFraction;
            // реальное время, а не игровое: работает даже при timeScale = 0
            nextDamageAllowed = Time.realtimeSinceStartup + invulnSeconds;
            HpChanged?.Invoke(Hp, MaxHp);
        }
    }
}
