using UnityEngine;
using TankGame.Core;

namespace TankGame.Combat
{
    /// <summary>Анимация взрыва: 5 кадров по очереди, масштаб под радиус урона.</summary>
    public class Explosion : PooledEntity
    {
        const float FrameTime = 0.05f;   // длительность одного кадра
        const int FrameCount = 6;
        const float VisualMult = 1.15f;  // взрыв чуть больше зоны урона — так сочнее
        static Sprite[] frames;

        SpriteRenderer sr;
        int frame;
        float timer;

        public static GameObject CreateFactoryTarget()
        {
            var go = new GameObject("Explosion");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 16; // выше снарядов и врагов
            go.AddComponent<Explosion>();
            return go;
        }

        static void LoadFrames()
        {
            if (frames != null) return;
            frames = new Sprite[FrameCount];
            for (int i = 0; i < FrameCount; i++)
                frames[i] = SpriteAtlas.Get("explosion_" + (i + 1));
        }

        public static void Spawn(Vector3 pos, float radius)
        {
            LoadFrames();
            var go = Pools.Get("explosion");
            go.GetComponent<Explosion>().Init(pos, radius);
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            poolKey = "explosion";
        }

        void Init(Vector3 pos, float radius)
        {
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, 0f, Random.value * 360f);
            frame = 0;
            timer = 0f;
            sr.sprite = frames[0];
            // Подгоняем размер картинки под радиус урона
            float spriteSize = frames[0] != null ? frames[0].bounds.size.x : 1f;
            float scale = spriteSize > 0.01f
                ? radius * 2f * VisualMult / spriteSize
                : radius;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer >= FrameTime)
            {
                timer = 0f;
                frame++;
                if (frame >= FrameCount)
                {
                    ReturnToPool();
                    return;
                }
                sr.sprite = frames[frame];
            }
        }
    }
}