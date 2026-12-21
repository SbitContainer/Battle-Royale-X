using UnityEngine;

namespace BattleRoyaleX
{
    public sealed class SkillVfxMotion : MonoBehaviour
    {
        public Vector3 spin = new Vector3(0f, 70f, 0f);
        public float pulse = 0.08f;
        Vector3 baseScale;
        float bornAt;
        bool isFlame;
        float phase;
        void Awake()
        {
            baseScale = transform.localScale;
            bornAt = Time.time;
            isFlame = name.StartsWith("FlameTongue_", System.StringComparison.Ordinal);
            phase = transform.GetSiblingIndex() * 2.4f;
        }
        void Update()
        {
            if (isFlame)
            {
                float t = Time.time - bornAt;
                float flicker = Mathf.Sin(23f * t + phase) + .5f * Mathf.Sin(37f * t - phase);
                transform.localScale = new Vector3(baseScale.x * (1f - .07f * flicker),
                    baseScale.y * (1f + pulse * flicker), baseScale.z);
                return;
            }
            transform.Rotate(spin * Time.deltaTime, Space.Self);
            transform.localScale = baseScale * (1f + Mathf.Sin((Time.time-bornAt)*6f)*pulse);
        }
    }

    public sealed class AreaCastPresentation : MonoBehaviour { }
}
