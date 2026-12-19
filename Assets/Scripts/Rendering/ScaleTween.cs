using UnityEngine;

namespace CubeWorld.Rendering
{
    /// <summary>Pequeña animación de escala: "pop" al aparecer y encogerse al desaparecer.</summary>
    public class ScaleTween : MonoBehaviour
    {
        private Vector3 _from, _to;
        private float _duration, _time;
        private bool _destroyAtEnd, _overshoot;

        public static void Pop(GameObject go, float duration = 0.18f)
        {
            var target = go.transform.localScale;
            Begin(go, target * 0.5f, target, duration, destroyAtEnd: false, overshoot: true);
        }

        public static void ShrinkAndDestroy(GameObject go, float duration = 0.2f)
        {
            Begin(go, go.transform.localScale, Vector3.zero, duration, destroyAtEnd: true, overshoot: false);
        }

        private static void Begin(GameObject go, Vector3 from, Vector3 to, float duration, bool destroyAtEnd, bool overshoot)
        {
            var tween = go.GetComponent<ScaleTween>();
            if (tween == null) tween = go.AddComponent<ScaleTween>();
            tween._from = from;
            tween._to = to;
            tween._duration = Mathf.Max(0.01f, duration);
            tween._time = 0f;
            tween._destroyAtEnd = destroyAtEnd;
            tween._overshoot = overshoot;
            go.transform.localScale = from;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            float k = Mathf.Clamp01(_time / _duration);
            float e = _overshoot ? EaseOutBack(k) : k * k;
            transform.localScale = Vector3.LerpUnclamped(_from, _to, e);
            if (k < 1f) return;

            if (_destroyAtEnd) Destroy(gameObject);
            else Destroy(this);
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
