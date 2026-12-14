using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using TankGame.Combat;
using TankGame.Enemies;
using TankGame.Pickups;
using TankGame.Player;
using TankGame.UI;
using TankGame.World;
using YG;

namespace TankGame.Core
{
    /// <summary>
    /// Единственный объект в сцене. Создаёт весь мир кодом:
    /// камеру, пол, пулы, игрока, спавнер, UI и связывает их с GameManager.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        void Start()
        {
            EnhancedTouchSupport.Enable();
            LocalizationManager.Init();
            Pools.Reset();
            UpgradeSystem.Reset();
            PartsCatalog.Reset();

            // --- Пол (тайловый фон) ---
            var ground = new GameObject("Ground");
            var groundSr = ground.AddComponent<SpriteRenderer>();
            var bgTile = SpriteAtlas.Get("background_tile");
            if (bgTile != null)
            {
                // Тайловый режим: спрайт повторяется на всю заданную область
                groundSr.sprite = bgTile;
                groundSr.drawMode = SpriteDrawMode.Tiled;
                groundSr.size = new Vector2(400f, 400f);
                groundSr.color = Color.white; // не тонируем тайл — используем его цвета как есть
            }
            else
            {
                // Запасной вариант, если файл тайла ещё не создан
                groundSr.sprite = SpriteAtlas.White;
                ground.transform.localScale = new Vector3(400f, 400f, 1f);
                groundSr.color = new Color(0.10f, 0.13f, 0.11f);
            }
            groundSr.sortingOrder = -10;

            // --- Камера ---
            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.06f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.AddComponent<AudioListener>();
            var follow = camGo.AddComponent<CameraFollow>();

            // --- Пулы ---
            var poolsRoot = new GameObject("Pools").transform;
            Pools.Register("projectile", Projectile.CreateFactoryTarget, poolsRoot, 40);
            Pools.Register("enemyShot", EnemyShot.CreateFactoryTarget, poolsRoot, 30);
            Pools.Register("gem", XPGem.CreateFactoryTarget, poolsRoot, 60);
            Pools.Register("part", PartPickup.CreateFactoryTarget, poolsRoot, 10);
            Pools.Register("medkit", MedkitPickup.CreateFactoryTarget, poolsRoot, 3);
            Pools.Register("explosion", Explosion.CreateFactoryTarget, poolsRoot, 12);

            // --- Менеджер ---
            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<MusicManager>();

            // --- Деревья ---
            var treeFieldGo = new GameObject("TreeField");
            var treeField = treeFieldGo.AddComponent<TreeField>();
            treeField.Generate();

            // --- Камни (не пересекаются с деревьями) ---
            var rockFieldGo = new GameObject("RockField");
            var rockField = rockFieldGo.AddComponent<RockField>();
            rockField.Generate();

            // --- Игрок ---
            var player = TankController.Create();
            follow.target = player.transform;

            // --- Спавнер врагов и аптечек ---
            var spawner = gmGo.AddComponent<EnemySpawner>();
            spawner.cameraFollow = follow;
            gmGo.AddComponent<MedkitSpawner>();

            // --- UI ---
            var ui = UIController.Create();

            gm.Player = player;
            gm.Spawner = spawner;
            gm.UI = ui;
            gm.Stats = player.Stats;
            gm.Parts = player.Parts;
            ui.Init(gm);

            // 1.19.2 Game Ready: сообщаем платформе что игра готова к взаимодействию строго после построения меню
            YG2.GameReadyAPI();

            if (GameManager.quickRestartNext)
            {
                GameManager.quickRestartNext = false;
                gm.StartRun();
            }
        }
    }
}
