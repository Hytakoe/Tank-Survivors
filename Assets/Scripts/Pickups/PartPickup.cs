using UnityEngine;
using TankGame.Core;
using TankGame.Data;

namespace TankGame.Pickups
{
    /// <summary>Выпавшая деталь танка: при подборе открывается диалог «установить / разобрать».</summary>
    public class PartPickup : PooledEntity
    {
        public TankPartData Part { get; private set; }

        SpriteRenderer sr;
        float pulse;

        public static GameObject CreateFactoryTarget()
        {
            var go = new GameObject("PartPickup");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteAtlas.Get("part_icon");
            sr.sortingOrder = 4;
            go.AddComponent<PartPickup>();
            return go;
        }

        public static void Spawn(Vector3 pos, TankPartData part)
        {
            if (part == null) return;
            var go = Pools.Get("part");
            go.GetComponent<PartPickup>().Init(pos, part);
        }

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            poolKey = "part";
        }

        void Init(Vector3 pos, TankPartData part)
        {
            transform.position = pos;
            Part = part;
            // Показываем иконку конкретной детали; если её нет — общую иконку.
            Sprite sp = SpriteAtlas.Get(part.iconName);
            sr.sprite = sp != null ? sp : SpriteAtlas.Get("part_icon");
            sr.color = RarityInfo.ColorOf(part.rarity);
            pulse = 0f;
        }

        void Update()
        {
            pulse += Time.deltaTime * 4f;
            float s = 0.8f + 0.12f * Mathf.Sin(pulse);
            transform.localScale = Vector3.one * s;
            transform.Rotate(0f, 0f, 40f * Time.deltaTime);

            var gm = GameManager.Instance;
            var player = gm != null ? gm.Player : null;
            if (player == null || player.IsDead) return;

            float dist = ((Vector2)(player.transform.position - transform.position)).magnitude;
            if (dist < 0.75f && gm.State == RunState.Playing)
            {
                gm.OpenPartChoice(Part);
                ReturnToPool();
            }
        }
    }
}
