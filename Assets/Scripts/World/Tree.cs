using UnityEngine;

namespace TankGame.World
{
    /// <summary>Дерево: ствол с коллизией и листва, которая становится прозрачной, когда игрок под ней.</summary>
    public class Tree : MonoBehaviour
    {
        public float CollisionRadius { get; private set; }
        public float FoliageRadius { get; private set; }

        SpriteRenderer trunkSr, foliageSr;
        Color foliageBaseColor = Color.white;
        bool foliageTransparent;

        public static Tree Create(Vector2 pos, Sprite trunkSprite, Sprite foliageSprite,
            float scale, float collisionRadius, float foliageRadius)
        {
            var go = new GameObject("Tree");
            go.transform.position = pos;

            var tree = go.AddComponent<Tree>();
            tree.CollisionRadius = collisionRadius * scale;
            tree.FoliageRadius = foliageRadius * scale;

            // Ствол — нижний слой, рисуется под танком
            tree.trunkSr = go.AddComponent<SpriteRenderer>();
            tree.trunkSr.sprite = trunkSprite;
            tree.trunkSr.sortingOrder = 6;

            // Листва — верхний слой, рисуется над танком
            var foliageGo = new GameObject("Foliage");
            foliageGo.transform.SetParent(go.transform, false);
            foliageGo.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            tree.foliageSr = foliageGo.AddComponent<SpriteRenderer>();
            tree.foliageSr.sprite = foliageSprite;
            tree.foliageSr.sortingOrder = 20;
            tree.foliageSr.color = tree.foliageBaseColor;

            go.transform.localScale = Vector3.one * scale;
            return tree;
        }

        public void SetFoliageTransparent(bool transparent)
        {
            if (foliageTransparent == transparent) return;
            foliageTransparent = transparent;
            if (foliageSr == null) return;
            // На 90% прозрачная: alpha = 0.1
            foliageSr.color = transparent
                ? new Color(foliageBaseColor.r, foliageBaseColor.g, foliageBaseColor.b, 0.1f)
                : foliageBaseColor;
        }
    }
}