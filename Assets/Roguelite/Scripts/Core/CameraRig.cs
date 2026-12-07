using UnityEngine;

namespace Rogue
{
    /// <summary>Yumuşak takip, ileri bakış, düşerken aşağı bakma, oda sınırları ve travma tabanlı sarsıntı.</summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        public Transform target;
        public Camera cam;
        public Rect bounds;
        public bool useBounds;
        public float baseSize = 7.2f;

        Vector3 smoothPos;
        Vector3 vel;
        float lookAhead;
        float trauma;
        float zoomPulse;
        float seed;

        void Awake()
        {
            I = this;
            if (cam == null) cam = GetComponent<Camera>();
            seed = Random.value * 100f;
            cam.orthographicSize = baseSize;
        }

        public void Snap()
        {
            if (target == null) return;
            smoothPos = Desired();
            vel = Vector3.zero;
            transform.position = Clamp(smoothPos);
        }

        public void AddTrauma(float t) { trauma = Mathf.Clamp01(trauma + t * Settings.Shake); }
        public void Punch(float amount) { zoomPulse = Mathf.Max(zoomPulse, amount); }

        Vector3 Desired()
        {
            Vector3 p = target.position;
            var pc = target.GetComponent<PlayerController>();
            float yBias = 1.2f;
            if (pc != null)
            {
                float desiredLook = pc.Facing * 2.2f + pc.Velocity.x * 0.12f;
                lookAhead = Mathf.Lerp(lookAhead, desiredLook, Time.deltaTime * 2.5f);
                if (pc.Velocity.y < -12f) yBias = -1.5f;
            }
            return new Vector3(p.x + lookAhead, p.y + yBias, -10f);
        }

        Vector3 Clamp(Vector3 p)
        {
            if (!useBounds) return p;
            float h = cam.orthographicSize;
            float w = h * cam.aspect;
            float minX = bounds.xMin + w, maxX = bounds.xMax - w;
            float minY = bounds.yMin + h, maxY = bounds.yMax - h;
            p.x = minX > maxX ? bounds.center.x : Mathf.Clamp(p.x, minX, maxX);
            p.y = minY > maxY ? bounds.center.y : Mathf.Clamp(p.y, minY, maxY);
            return p;
        }

        void LateUpdate()
        {
            if (target != null)
            {
                Vector3 desired = Desired();
                float smoothX = 0.12f, smoothY = 0.18f;
                smoothPos.x = Mathf.SmoothDamp(smoothPos.x, desired.x, ref vel.x, smoothX, Mathf.Infinity, Time.unscaledDeltaTime);
                smoothPos.y = Mathf.SmoothDamp(smoothPos.y, desired.y, ref vel.y, smoothY, Mathf.Infinity, Time.unscaledDeltaTime);
                smoothPos.z = -10f;
            }

            Vector3 pos = Clamp(smoothPos);
            float shake = trauma * trauma;
            float t = Time.unscaledTime * 25f;
            pos.x += (Mathf.PerlinNoise(seed, t) - 0.5f) * 1.2f * shake;
            pos.y += (Mathf.PerlinNoise(seed + 10, t) - 0.5f) * 1.2f * shake;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0, 0, (Mathf.PerlinNoise(seed + 20, t) - 0.5f) * 4f * shake);
            trauma = Mathf.Max(0, trauma - Time.unscaledDeltaTime * 1.6f);

            zoomPulse = Mathf.Max(0, zoomPulse - Time.unscaledDeltaTime * 2f);
            cam.orthographicSize = baseSize - zoomPulse;
        }
    }
}
