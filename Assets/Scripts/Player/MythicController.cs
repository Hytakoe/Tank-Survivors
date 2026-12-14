using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TankGame.Core;
using TankGame.Data;
using TankGame.Enemies;
using TankGame.Combat;

namespace TankGame.Player
{
    public class MythicController : MonoBehaviour
    {
        TankController tank;
        RunStats stats;
        PlayerParts parts;
        Transform extraTurretPivot;
        float mineTimer;
        float scoutFireCooldown;
        float barrelCooldown;
        float barrelBuffEnd;
        bool barrelBuffActive;
        string activeBarrelArch = "";
        // для UI
        public float CooldownRemaining => Mathf.Max(0f, barrelCooldown - Time.time);
        public float CooldownTotal { get; private set; } = 10f;
        public float BuffRemaining => Mathf.Max(0f, barrelBuffEnd - Time.time);
        public bool IsMythicBarrel => parts != null && parts.Barrel != null && parts.Barrel.rarity == Rarity.Mythic;
        public bool CanUseActive => IsMythicBarrel && Time.time >= barrelCooldown && GameManager.Instance != null && GameManager.Instance.State == RunState.Playing;

        void Awake()
        {
            tank = GetComponent<TankController>();
        }

        public void Init(RunStats s, PlayerParts p)
        {
            stats = s;
            parts = p;
            parts.Changed += OnPartsChanged;
            stats.Changed += OnStatsChanged;
            OnPartsChanged();
        }

        void OnDestroy()
        {
            if (parts != null) parts.Changed -= OnPartsChanged;
            if (stats != null) stats.Changed -= OnStatsChanged;
        }

        void OnPartsChanged()
        {
            // сброс кулдауна при смене пушки
            string arch = GetArch(parts.Barrel);
            if (arch != activeBarrelArch)
            {
                activeBarrelArch = arch;
                barrelCooldown = 0f;
                barrelBuffEnd = 0f;
                CooldownTotal = GetCooldownForArch(arch);
            }
            SetupScoutTurret();
            OnStatsChanged();
        }

        string GetArch(TankPartData data)
        {
            if (data == null || data.rarity != Rarity.Mythic) return "";
            // iconName = icon_Hull_heavy_v2 etc
            string n = data.iconName;
            // arch is middle part: Hull_standard etc
            // title mapping not needed, use icon
            if (n.Contains("rail")) return "rail";
            if (n.Contains("standard") && data.partType==PartType.Barrel) return "standard";
            if (n.Contains("ap")) return "ap";
            if (n.Contains("cannon")) return "cannon";
            if (n.Contains("duplex")) return "duplex";
            if (n.Contains("shotgun")) return "shotgun";
            if (n.Contains("mg")) return "mg";
            // turret/hull fallback via title
            if (data.partType==PartType.Turret)
            {
                if (n.Contains("standard")) return "turret_standard";
                if (n.Contains("fast")) return "turret_fast";
                if (n.Contains("sniper")) return "turret_sniper";
                if (n.Contains("command")) return "turret_command";
                if (n.Contains("storm")) return "turret_storm";
            }
            if (data.partType==PartType.Hull)
            {
                if (n.Contains("standard") && data.partType==PartType.Hull) return "hull_standard";
                if (n.Contains("light")) return "hull_light";
                if (n.Contains("scout_h")) return "hull_scout_h";
                if (n.Contains("heavy")) return "hull_heavy";
                if (n.Contains("fortress")) return "hull_fortress";
            }
            return data.iconName;
        }

        float GetCooldownForArch(string arch) => arch switch
        {
            "rail" => 10f,
            "standard" => 10f,
            "ap" => 10f,
            "cannon" => 30f,
            "duplex" => 10f,
            "shotgun" => 15f,
            "mg" => 15f,
            _ => 10f
        };

        void OnStatsChanged()
        {
            if (parts == null || stats == null) return;
            // применяем пассивки после пересчёта статов
            // хулл стандарт — все ×1.5
            var hull = parts.Hull;
            if (hull != null && hull.rarity==Rarity.Mythic && GetArch(hull)=="hull_standard")
            {
                foreach (StatType t in System.Enum.GetValues(typeof(StatType)))
                {
                    if (stats.Values.ContainsKey(t))
                        stats.Values[t] *= 1.5f;
                }
            }
            var turret = parts.Turret;
            if (turret != null && turret.rarity==Rarity.Mythic)
            {
                string arch = GetArch(turret);
                if (arch=="turret_fast")
                {
                    if (stats.Values.ContainsKey(StatType.TurnSpeed))
                        stats.Values[StatType.TurnSpeed] *= 11f; // +1000%
                }
                else if (arch=="turret_sniper")
                {
                    stats.Values[StatType.CritChance] = 1f;
                    if (stats.Values.ContainsKey(StatType.CritDamage))
                        stats.Values[StatType.CritDamage] += 2f;
                    else
                        stats.Values[StatType.CritDamage]=2.5f;
                }
                else if (arch=="turret_command")
                {
                    if (stats.Values.ContainsKey(StatType.XpGain))
                        stats.Values[StatType.XpGain] *= 2.5f;
                }
                else if (arch=="turret_storm")
                {
                    if (stats.Values.ContainsKey(StatType.FireRate))
                        stats.Values[StatType.FireRate] *= 2.5f;
                }
            }
            // бафф от активной пушки (временный)
            if (barrelBuffActive && Time.time < barrelBuffEnd && IsMythicBarrel)
            {
                ApplyBarrelBuff();
            }
            else barrelBuffActive = false;
        }

        void ApplyBarrelBuff()
        {
            string arch = activeBarrelArch;
            if (arch=="standard")
            {
                // размер снаряда обрабатывается в Projectile scale через TankController, урон 2×
                if (stats.Values.ContainsKey(StatType.Damage))
                    stats.Values[StatType.Damage] *= 2f;
            }
            else if (arch=="ap")
            {
                if (stats.Values.ContainsKey(StatType.ProjectileSpeed)) stats.Values[StatType.ProjectileSpeed] *= 4f;
                if (stats.Values.ContainsKey(StatType.Pierce)) stats.Values[StatType.Pierce] += 5f;
            }
            else if (arch=="duplex")
            {
                if (stats.Values.ContainsKey(StatType.Projectiles)) stats.Values[StatType.Projectiles] *= 2f;
            }
            else if (arch=="mg")
            {
                if (stats.Values.ContainsKey(StatType.FireRate)) stats.Values[StatType.FireRate] *= 4f;
            }
        }

        void SetupScoutTurret()
        {
            var hull = parts?.Hull;
            bool need = hull!=null && hull.rarity==Rarity.Mythic && GetArch(hull)=="hull_scout_h";
            if (need && extraTurretPivot==null)
            {
                var go = new GameObject("ScoutTurret");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, -0.2f, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = SpriteAtlas.Get("turret");
                sr.color = hull.tint;
                sr.sortingOrder = 13;
                extraTurretPivot = go.transform;
            }
            else if (!need && extraTurretPivot!=null)
            {
                Destroy(extraTurretPivot.gameObject);
                extraTurretPivot=null;
            }
        }

        void Update()
        {
            if (tank == null || GameManager.Instance==null) return;
            if (GameManager.Instance.State != RunState.Playing) return;
            HandleHullPassives();
            HandleBarrelInput();
            HandleBarrelBuffExpiry();
            HandleScoutTurret();
        }

        void HandleHullPassives()
        {
            var hull = parts.Hull;
            if (hull==null || hull.rarity!=Rarity.Mythic) return;
            string arch = GetArch(hull);
            if (arch=="hull_heavy")
            {
                mineTimer -= Time.deltaTime;
                if (mineTimer<=0f)
                {
                    mineTimer = 4f;
                    SpawnMine();
                }
            }
        }

        void SpawnMine()
        {
            // мина — оставляем на месте танка, через 0.5с активируется
            var go = new GameObject("Mine");
            go.transform.position = transform.position;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("mine") ?? SpriteAtlas.Get("enemy_hex");
            sr.color = Color.white;
            sr.sortingOrder = 8;
            go.transform.localScale = Vector3.one * 0.6f;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;
            var mine = go.AddComponent<MineComp>();
            float dmg = stats.Get(StatType.Damage)*5f;
            mine.Init(dmg);
        }

        class MineComp : MonoBehaviour
        {
            float dmg;
            float life=12f;
            bool armed;
            float armTime=0.5f;
            public void Init(float d){ dmg=d; }
            void Update()
            {
                armTime-=Time.deltaTime;
                if (!armed && armTime<=0f) armed=true;
                life-=Time.deltaTime;
                if (life<=0f) Destroy(gameObject);
                if (!armed) return;
                // проверка врагов в радиусе 1.2
                foreach(var e in GameManager.Instance.Enemies.ToArray())
                {
                    if (e==null||!e.IsAlive) continue;
                    if ((e.transform.position-transform.position).sqrMagnitude < 1.44f)
                    {
                        // взрыв
                        Explosion.Spawn(transform.position, 1.2f);
                        foreach(var en in GameManager.Instance.Enemies.ToArray())
                        {
                            if ((en.transform.position-transform.position).sqrMagnitude < 2.25f)
                                en.TakeDamage(dmg);
                        }
                        Destroy(gameObject);
                        break;
                    }
                }
            }
        }

        void HandleScoutTurret()
        {
            if (extraTurretPivot==null) return;
            // поворот к ближайшему
            Enemy nearest=null; float best=float.MaxValue;
            foreach(var e in GameManager.Instance.Enemies)
            {
                if (e==null||!e.IsAlive) continue;
                float sq=(e.transform.position-extraTurretPivot.position).sqrMagnitude;
                if (sq<best){best=sq; nearest=e;}
            }
            if (nearest!=null)
            {
                Vector2 dir = nearest.transform.position - extraTurretPivot.position;
                float ang = Mathf.Atan2(dir.y, dir.x)*Mathf.Rad2Deg -90f;
                extraTurretPivot.rotation = Quaternion.RotateTowards(extraTurretPivot.rotation, Quaternion.Euler(0,0,ang), 400f*Time.deltaTime);
                scoutFireCooldown-=Time.deltaTime;
                if (scoutFireCooldown<=0f)
                {
                    scoutFireCooldown = 1f/Mathf.Max(0.5f, stats.Get(StatType.FireRate)*0.7f);
                    Vector3 muzzle = extraTurretPivot.TransformPoint(new Vector3(0,0.36f,0));
                    Vector2 d = (nearest.transform.position - extraTurretPivot.position).normalized;
                    float speed = stats.Get(StatType.ProjectileSpeed);
                    float dmg = stats.Get(StatType.Damage);
                    Projectile.Spawn(muzzle, d*speed, dmg, false, stats.GetInt(StatType.Pierce), stats.Get(StatType.BlastRadius));
                }
            }
        }

        void HandleBarrelInput()
        {
            if (!IsMythicBarrel) return;
            bool pressed=false;
            if (UnityEngine.InputSystem.Keyboard.current!=null && UnityEngine.InputSystem.Keyboard.current.qKey.wasPressedThisFrame) pressed=true;
            if (UnityEngine.InputSystem.Keyboard.current!=null && UnityEngine.InputSystem.Keyboard.current.spaceKey.wasPressedThisFrame) pressed=true;
            if (pressed && CanUseActive) ActivateBarrel();
        }

        void HandleBarrelBuffExpiry()
        {
            if (barrelBuffActive && Time.time >= barrelBuffEnd)
            {
                barrelBuffActive=false;
                // пересчитать статы
                // триггерим rebuild через фиктивный Changed
                // проще вызвать OnStatsChanged
                OnStatsChanged();
            }
        }

        public void ActivateBarrel()
        {
            if (!CanUseActive) return;
            string arch = activeBarrelArch;
            CooldownTotal = GetCooldownForArch(arch);
            barrelCooldown = Time.time + CooldownTotal;
            switch(arch)
            {
                case "rail": DoRailBeam(); break;
                case "cannon": DoCannonStrike(); break;
                case "shotgun": DoCircular(); break;
                default:
                    // бафф на 10с
                    barrelBuffActive=true;
                    barrelBuffEnd = Time.time + 10f;
                    // для shotgun/mg у которых длительность 10 но кд 15, уже учтено
                    OnStatsChanged();
                    break;
            }
            // для мгновенных тоже ставим визуальный бафф? нет
            // если бафф, OnStatsChanged уже применил
        }

        void DoRailBeam()
        {
            // луч вперёд
            Vector3 start = tank.transform.position + tank.transform.up*0.5f;
            Vector2 dir = tank.transform.up;
            float dmg = stats.Get(StatType.Damage)*10f;
            // рейкаст по врагам в радиусе луча 20 длина, ширина 0.6
            foreach(var e in GameManager.Instance.Enemies.ToArray())
            {
                if (e==null||!e.IsAlive) continue;
                Vector2 to = e.transform.position - start;
                float proj = Vector2.Dot(to, dir);
                if (proj<0 || proj>22f) continue;
                Vector2 perp = to - dir*proj;
                if (perp.sqrMagnitude < 0.36f)
                {
                    e.TakeDamage(dmg);
                }
            }
            // визуальный эффект луча
            var go = new GameObject("Beam");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount=2;
            lr.SetPosition(0,start);
            lr.SetPosition(1,start+(Vector3)dir*22f);
            lr.startWidth=0.4f; lr.endWidth=0.15f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor=lr.endColor=new Color(1,0.2f,0.2f,0.9f);
            lr.sortingOrder=18;
            Destroy(go,0.25f);
            Explosion.Spawn(start+ (Vector3)dir*11f, 1f);
        }

        void DoCannonStrike()
        {
            Vector3 target;
            // курсор или ближайший враг
            if (UnityEngine.InputSystem.Mouse.current!=null && !Application.isMobilePlatform)
            {
                Vector2 mp = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                var cam = Camera.main;
                target = cam.ScreenToWorldPoint(new Vector3(mp.x, mp.y, -cam.transform.position.z));
                target.z=0;
            }
            else
            {
                // ближайший враг
                Enemy near=null; float best=float.MaxValue;
                foreach(var e in GameManager.Instance.Enemies){ if(e==null||!e.IsAlive) continue; float sq=(e.transform.position-transform.position).sqrMagnitude; if(sq<best){best=sq; near=e;}}
                target = near!=null? near.transform.position: transform.position + (Vector3)UnityEngine.Random.insideUnitCircle.normalized*4f;
            }
            float dmg = stats.Get(StatType.Damage)*50f;
            // задержка 0.3с маркер
            var marker = new GameObject("CannonMarker");
            marker.transform.position = target;
            var sr = marker.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("enemy_hex");
            sr.color = new Color(1,0,0,0.5f);
            sr.sortingOrder=15;
            marker.transform.localScale=Vector3.one*1.2f;
            GameObject.Destroy(marker,0.35f);
            // взрыв через 0.35
            var self=this;
            StartCoroutine(DelayedCannon(target,dmg));
        }
        IEnumerator DelayedCannon(Vector3 pos,float dmg)
        {
            yield return new WaitForSeconds(0.35f);
            Explosion.Spawn(pos,4f);
            foreach(var e in GameManager.Instance.Enemies.ToArray())
            {
                if ((e.transform.position-pos).sqrMagnitude < 16f)
                    e.TakeDamage(dmg);
            }
        }

        void DoCircular()
        {
            float dmg = stats.Get(StatType.Damage);
            int pierce = stats.GetInt(StatType.Pierce);
            float speed = stats.Get(StatType.ProjectileSpeed);
            float blast = stats.Get(StatType.BlastRadius);
            Vector3 muzzle = transform.position;
            for(int a=0;a<360;a+=15)
            {
                float rad = a*Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Projectile.Spawn(muzzle, dir*speed, dmg, false, pierce, blast);
            }
        }

        // хуки для TankController
        public bool IsLightMovingBonusActive { get { return parts!=null && parts.Hull!=null && parts.Hull.rarity==Rarity.Mythic && GetArch(parts.Hull)=="hull_light"; } }
        public bool IsFortressContactActive { get { return parts!=null && parts.Hull!=null && parts.Hull.rarity==Rarity.Mythic && GetArch(parts.Hull)=="hull_fortress"; } }

        public bool ShouldFireBackward { get { return parts.Turret!=null && parts.Turret.rarity==Rarity.Mythic && GetArch(parts.Turret)=="turret_standard"; } }
        public bool IsStandardBarrelBuffActive { get { return barrelBuffActive && activeBarrelArch=="standard"; } }
        public bool IsDuplexBuffActive { get { return barrelBuffActive && activeBarrelArch=="duplex"; } }
        public bool IsMgBuffActive { get { return barrelBuffActive && activeBarrelArch=="mg"; } }
        public bool IsApBuffActive { get { return barrelBuffActive && activeBarrelArch=="ap"; } }
    }
}
