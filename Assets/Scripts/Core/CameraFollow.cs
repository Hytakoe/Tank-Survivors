using UnityEngine;

namespace TankGame.Core
{
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float lerp = 6f;

        Camera cam;

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 p = Vector3.Lerp(transform.position, target.position, lerp * Time.deltaTime);
            p.z = transform.position.z;
            // Не даём камере показать за пределы карты (чёрные поля)
            if (cam == null) cam = GetComponent<Camera>();
            float vert = cam.orthographicSize;
            float horiz = vert * cam.aspect;
            const float MAP_HALF = 200f;
            p.x = Mathf.Clamp(p.x, -MAP_HALF + horiz, MAP_HALF - horiz);
            p.y = Mathf.Clamp(p.y, -MAP_HALF + vert, MAP_HALF - vert);
            transform.position = p;
        }

        /// <summary>Радиус кольца за пределами экрана — там спавним врагов.</summary>
        public float SpawnRadius
        {
            get
            {
                if (cam == null) cam = GetComponent<Camera>();
                float h = cam.orthographicSize;
                float w = h * cam.aspect;
                return Mathf.Sqrt(h * h + w * w) + 1.5f;
            }
        }
    }
}
