using UnityEngine;

namespace PhoneGame
{
    /// <summary>Third-person orbit camera. Rotated by touch drag (TouchLookArea), zoomed by pinch / mouse wheel.</summary>
    public class CameraController : MonoBehaviour
    {
        public static CameraController Instance { get; private set; }

        public float distance = 9f;
        public float minDistance = 4f;
        public float maxDistance = 18f;
        public float minPitch = -5f;
        public float maxPitch = 70f;
        public float lookSensitivity = 1.4f;

        Transform target;
        float yaw, pitch = 22f;

        public void Init(Transform t)
        {
            Instance = this;
            target = t;
            yaw = t.eulerAngles.y;
            LateUpdate();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Delta in screen pixels.</summary>
        public void AddLook(Vector2 delta)
        {
            float k = 180f / Mathf.Max(1, Screen.height) * lookSensitivity;
            yaw += delta.x * k;
            pitch = Mathf.Clamp(pitch - delta.y * k, minPitch, maxPitch);
        }

        public void AddZoom(float delta) => distance = Mathf.Clamp(distance - delta, minDistance, maxDistance);

        void LateUpdate()
        {
            if (target == null) return;
            float scroll = InputShim.ScrollDelta();
            if (Mathf.Abs(scroll) > 0.01f) AddZoom(scroll);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = target.position + Vector3.up * 1.6f;
            Vector3 pos = focus - rot * Vector3.forward * distance;
            float ground = TerrainSampler.Height(pos.x, pos.z) + 0.6f;
            if (pos.y < ground) pos.y = ground;
            transform.position = pos;
            transform.LookAt(focus);
        }
    }
}
