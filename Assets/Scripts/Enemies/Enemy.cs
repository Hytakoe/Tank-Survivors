using UnityEngine;
using TankGame.Core;
using TankGame.Data;
using TankGame.Pickups;
using TankGame.World;

namespace TankGame.Enemies
{
    /// <summary>Враг: преследует игрока, толкается с соседями, наносит контактный урон, дропает опыт и детали.</summary>
    public class Enemy : PooledEntity
    {
        public EnemyData Data { get; private set; }
        public bool IsAlive { get; private set; }
        public float Hp { get; private set; }
        public float MaxHp { get; private set; }
        public float HitRadius { get; private set; }

        SpriteRenderer sr;
        float damage;
        float shotDamage;
        float contactTimer;
        float shotTimer;
        float effectiveMoveSpeed;

        // анти-кайтинг: неприкаянные враги заменяются новыми
        float lifeTimer;
        float timeSinceDamage;
        float despawnCheckTimer;
        bool tookDamage;
        bool isRecycler; // ~половина врагов исчезает за экраном при полном здоровье

        public static GameObject CreateFactoryTarget()
        {
            var go = new GameObject("Enemy");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("enemy_square");
            sr.sortingOrder = 5;
            go.AddComponent<Enemy>();
            return go;
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            poolKey = "enemy";
        }

        void OnEnable()
        {
            if (GameManager.Instance != null) GameManager.Instance.AddEnemy(this);
        }

        void OnDisable()
        {
            if (GameManager.Instance != null) GameManager.Instance.RemoveEnemy(this);
        }

        public void Init(EnemyData data, Vector3 pos, float hpMult, float dmgMult)
        {
            Data = data;
            transform.position = pos;
            transform.localScale = Vector3.one * data.scale;
            transform.rotation = Quaternion.identity;

            sr.sprite = SpriteAtlas.Get(data.spriteName);
            sr.color = data.tint;

            // Особый охотник: HP ровно 200, скорость 1.1× от игрока
            if (data.isHunter)
            {
                MaxHp = 200f;
                var playerForInit = GameManager.Instance != null ? GameManager.Instance.Player : null;
                float playerSpeed = 3.5f;
                if (playerForInit != null && playerForInit.Stats != null) playerSpeed = playerForInit.Stats.Get(StatType.MoveSpeed);
                effectiveMoveSpeed = playerSpeed * 1.1f;
            }
            else
            {
                MaxHp = Mathf.Max(1f, data.maxHp * hpMult);
                effectiveMoveSpeed = data.moveSpeed;
            }
            Hp = MaxHp;
            damage = data.contactDamage * dmgMult;
            shotDamage = data.shotDamage * dmgMult;
            HitRadius = 0.5f * data.scale;
            IsAlive = true;
            contactTimer = 0f;
            shotTimer = data.shotInterval * Random.value; // первый выстрел не залпом у всех
            lifeTimer = 0f;
            timeSinceDamage = 0f;
            despawnCheckTimer = 0.5f;
            tookDamage = false;
            isRecycler = Random.value < 0.5f;
        }

        void Update()
        {
            if (!IsAlive) return;
            var gm = GameManager.Instance;
            var player = gm != null ? gm.Player : null;
            if (player == null || player.IsDead) return;
            // охотник постоянно держит скорость 1.1× от игрока
            if (Data != null && Data.isHunter && player.Stats != null)
                effectiveMoveSpeed = player.Stats.Get(StatType.MoveSpeed) * 1.1f;

            Vector2 toPlayer = player.transform.position - transform.position;
            float dist = toPlayer.magnitude;
            Vector2 dir = dist > 0.001f ? toPlayer / dist : Vector2.up;

            float dt = Time.deltaTime;

            // анти-кайтинг: проверяем реже, чем каждый кадр
            lifeTimer += dt;
            timeSinceDamage += dt;
            despawnCheckTimer -= dt;
            if (despawnCheckTimer <= 0f && !Data.isBoss)
            {
                despawnCheckTimer = 0.5f;
                // 60 сек без получения урона — враг заменяется, независимо от того, получал ли он урон ранее
                bool expired = timeSinceDamage >= 60f;
                // часть врагов с полным здоровьем за экраном тоже заменяется
                bool forgotten = isRecycler && dist > OffscreenRadius();

                if (expired || forgotten)
                {
                    DespawnAndReplace();
                    return;
                }
            }

            // поворот к игроку — общий для всех
            float target = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.Euler(0f, 0f, target), 360f * dt);

            if (Data.isRanged)
            {
                UpdateRanged(player, dir, dist, dt);
                return;
            }

            // расталкивание с соседями, чтобы мобы не слипались в точку
            Vector2 sep = Vector2.zero;
            var others = gm.Enemies;
            for (int i = 0; i < others.Count; i++)
            {
                var o = others[i];
                if (o == null || o == this || !o.IsAlive) continue;
                Vector2 d = transform.position - o.transform.position;
                float minDist = HitRadius + o.HitRadius;
                float sq = d.sqrMagnitude;
                if (sq < minDist * minDist && sq > 0.0001f)
                    sep += d / Mathf.Sqrt(sq) * (minDist - Mathf.Sqrt(sq));
            }

            Vector2 step = (dir * effectiveMoveSpeed + sep * 4f) * dt;
            step = Vector2.ClampMagnitude(step, effectiveMoveSpeed * 1.6f * dt + sep.magnitude);
            transform.position += (Vector3)step;

            if (TreeField.Instance != null)
                TreeField.Instance.PushOut(transform, HitRadius);
            if (RockField.Instance != null)
                RockField.Instance.PushOut(transform, HitRadius);

            contactTimer -= dt;
            if (dist < HitRadius + 0.45f && contactTimer <= 0f)
            {
                contactTimer = Data.contactCooldown;
                player.TakeDamage(damage);
            }
        }

        /// <summary>Стрелок: держит дистанцию (подходит/отходит) и стреляет по игроку.</summary>
        void UpdateRanged(Player.TankController player, Vector2 dir, float dist, float dt)
        {
            Vector2 desired = Vector2.zero;
            if (dist > Data.attackRange * 0.95f) desired = dir;        // подойти на выстрел
            else if (dist < Data.preferredRange) desired = -dir;       // отойти подальше
            transform.position += (Vector3)(desired * effectiveMoveSpeed * dt);

            if (TreeField.Instance != null)
                TreeField.Instance.PushOut(transform, HitRadius);
            if (RockField.Instance != null)
                RockField.Instance.PushOut(transform, HitRadius);

            shotTimer -= dt;
            if (dist <= Data.attackRange && shotTimer <= 0f)
            {
                shotTimer = Data.shotInterval;
                Vector3 muzzle = transform.position + (Vector3)(dir * (HitRadius + 0.15f));
                Combat.EnemyShot.Spawn(muzzle, dir, Data.shotSpeed, shotDamage);
            }
        }

        public void TakeDamage(float amount)
        {
            if (!IsAlive) return;
            tookDamage = true;
            timeSinceDamage = 0f;
            Hp -= amount;
            if (Hp <= 0f) Die();
        }

        /// <summary>Радиус «за экраном»: чуть больше полудиагонали видимой области.</summary>
        static float OffscreenRadius()
        {
            var cam = Camera.main;
            if (cam == null) return 15f;
            float h = cam.orthographicSize;
            float w = h * cam.aspect;
            return Mathf.Sqrt(h * h + w * w) + 2.5f;
        }

        /// <summary>Враг исчезает без дропа, а спавнер выпускает на его место свежего — рядом с игроком.</summary>
        void DespawnAndReplace()
        {
            IsAlive = false;
            ReturnToPool();
            var spawner = GameManager.Instance != null ? GameManager.Instance.Spawner : null;
            if (spawner != null) spawner.SpawnReplacement();
        }

        void Die()
        {
            IsAlive = false;
            GameManager.Instance.RegisterKill(this);

            if (Data.xpValue > 0f)
                XPGem.Spawn(transform.position, Data.xpValue);

            if (Data.isBoss)
            {
                // с босса гарантированно падает деталь высокой редкости, качество растёт со временем
                var part = PartsCatalog.RollPart(Rarity.Epic);
                if (part != null) PartPickup.Spawn(transform.position, part);
            }
            else
            {
                float minutes = GameManager.Instance != null ? GameManager.Instance.RunTime / 60f : 0f;
                float dropFactor = Mathf.Lerp(1f, 0.5f, Mathf.Clamp01(minutes / 12f)) * 0.5f; // со временем падает в 2 раза (было в 3)
                float effChance = Data.partDropChance * dropFactor;
                if (Random.value < effChance)
                {
                    var part = PartsCatalog.RollPart();
                    if (part != null) PartPickup.Spawn(transform.position, part);
                }
            }

            if (!Data.isBoss && Random.value < Data.medkitDropChance)
                MedkitPickup.Spawn(transform.position);

            ReturnToPool();
        }
    }
}
