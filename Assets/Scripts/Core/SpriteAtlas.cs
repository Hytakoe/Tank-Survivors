using System.Collections.Generic;
using UnityEngine;

namespace TankGame.Core
{
    /// <summary>Загружает спрайты из Resources/Art по имени. Подготовлено Tools → Tank Survivors.</summary>
    public static class SpriteAtlas
    {
        static Dictionary<string, Sprite> map;
        static Sprite whiteFallback;

        public static Sprite Get(string name)
        {
            if (map == null)
            {
                map = new Dictionary<string, Sprite>();
                foreach (var s in Resources.LoadAll<Sprite>("Art"))
                {
                    if (s == null) continue;
                    string key = s.name;
                    // Unity иногда добавляет суффикс _0 к имени спрайта (Single mode)
                    string stripped = key.EndsWith("_0") ? key.Substring(0, key.Length - 2) : key;
                    if (!map.ContainsKey(key)) map[key] = s;
                    if (!map.ContainsKey(stripped)) map[stripped] = s;
                    // также без префикса пути
                    if (!map.ContainsKey(s.name)) map[s.name] = s;
                }
                if (map.Count == 0)
                    Debug.LogError("Спрайты не найдены в Resources/Art. Запустите меню Tools → Tank Survivors → Настроить проект.");
            }
            if (map.TryGetValue(name, out var sp)) return sp;
            // fallback: пробуем с _0
            if (map.TryGetValue(name + "_0", out sp)) return sp;
            // прямой Resources.Load как последняя попытка
            sp = Resources.Load<Sprite>("Art/" + name);
            if (sp != null) { map[name] = sp; return sp; }
            Debug.LogWarning("Спрайт не найден: " + name);
            return null;
        }

        /// <summary>Белый спрайт для UI; если арт не настроен — создаётся программно.</summary>
        public static Sprite White
        {
            get
            {
                if (whiteFallback == null)
                {
                    var atlas = Get("ui_white");
                    if (atlas != null) { whiteFallback = atlas; return whiteFallback; }
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var px = new Color32[16];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(px);
                    tex.Apply();
                    whiteFallback = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                }
                return whiteFallback;
            }
        }
    }
}
