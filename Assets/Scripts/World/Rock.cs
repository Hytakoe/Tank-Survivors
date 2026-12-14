using UnityEngine;

namespace TankGame.World
{
    /// <summary>Камень: одиночный спрайт с коллизией, без прозрачности.</summary>
    public class Rock : MonoBehaviour
    {
        public float CollisionRadius { get; private set; }

        public static Rock Create(Vector2 pos, Sprite rockSprite, float scale, float collisionRadius)
        {
            var go = new GameObject("Rock");
            go.transform.position = pos;

            var rock = go.AddComponent<Rock>();
            rock.CollisionRadius = collisionRadius * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = rockSprite;
            sr.sortingOrder = 7; // между землёй и танком, чуть выше ствола
            sr.color = Color.white;

            go.transform.localScale = Vector3.one * scale;
            return rock;
        }
    }
}
