using System;

namespace cGUI.Animations;

public enum EaseType
{
    Linear, SmoothStep, InQuad, OutQuad, InOutCubic,
    InSine, OutSine, InOutSine,
    InExpo, OutExpo, InOutExpo,
    InCirc, OutCirc, InOutCirc,
    InElastic, OutElastic, InOutElastic,
    InBack, OutBack, InOutBack,
    InBounce, OutBounce, InOutBounce
}

public class StateTween<T>(float durationIn, float durationOut, Func<T, T, float, T> lerpFunc, EaseType easing) where T : struct
{
    private const float PI = 3.14159265358979323846f;

    private readonly Func<T, T, float, T> m_LerpFunc = lerpFunc;

    private readonly float m_InSpeed = durationIn > 0f ? 1f / durationIn : float.PositiveInfinity;
    private readonly float m_OutSpeed = durationOut > 0f ? 1f / durationOut : float.PositiveInfinity;
    private readonly EaseType m_Easing = easing;

    private float m_Progress = 0f;

    public float Progress => m_Progress;

    public void Update(bool targetState, float deltaTime)
    {
        if (targetState)
        {
            m_Progress = float.IsPositiveInfinity(m_InSpeed)
                ? 1f
                : Clamp01(m_Progress + m_InSpeed * deltaTime);
        }
        else
        {
            m_Progress = float.IsPositiveInfinity(m_OutSpeed)
                ? 0f
                : Clamp01(m_Progress - m_OutSpeed * deltaTime);
        }
    }

    public T Evaluate(T start, T end)
    {
        return m_LerpFunc(start, end, ApplyEasing(m_Progress, m_Easing));
    }

    private static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);

    private static float Pow(float x, float y) => (float)System.Math.Pow(x, y);
    private static float Sin(float x) => (float)System.Math.Sin(x);
    private static float Cos(float x) => (float)System.Math.Cos(x);
    private static float Sqrt(float x) => (float)System.Math.Sqrt(x);

    private static float EaseOutBounce(float t)
    {
        const float n1 = 7.5625f;
        const float d1 = 2.75f;

        if (t < 1f / d1)
            return n1 * t * t;
        if (t < 2f / d1)
        {
            t -= 1.5f / d1;
            return n1 * t * t + 0.75f;
        }
        if (t < 2.5f / d1)
        {
            t -= 2.25f / d1;
            return n1 * t * t + 0.9375f;
        }

        t -= 2.625f / d1;
        return n1 * t * t + 0.984375f;
    }

    private static float ApplyEasing(float t, EaseType type)
    {
        return type switch
        {
            EaseType.Linear => t,
            EaseType.SmoothStep => t * t * (3f - 2f * t),
            EaseType.InQuad => t * t,
            EaseType.OutQuad => t * (2f - t),
            EaseType.InOutCubic => t < 0.5f ? 4f * t * t * t : 1f - Pow(-2f * t + 2f, 3f) / 2f,

            EaseType.InSine => 1f - Cos((t * PI) / 2f),
            EaseType.OutSine => Sin((t * PI) / 2f),
            EaseType.InOutSine => -(Cos(PI * t) - 1f) / 2f,

            EaseType.InExpo => t == 0f ? 0f : Pow(2f, 10f * (t - 1f)),
            EaseType.OutExpo => t == 1f ? 1f : 1f - Pow(2f, -10f * t),
            EaseType.InOutExpo => t == 0f ? 0f : t == 1f ? 1f : t < 0.5f ? Pow(2f, 20f * t - 10f) / 2f : (2f - Pow(2f, -20f * t + 10f)) / 2f,

            EaseType.InCirc => -(Sqrt(1f - t * t) - 1f),
            EaseType.OutCirc => Sqrt(1f - Pow(t - 1f, 2f)),
            EaseType.InOutCirc => t < 0.5f ? (1f - Sqrt(1f - Pow(2f * t, 2f))) / 2f : (Sqrt(1f - Pow(-2f * t + 2f, 2f)) + 1f) / 2f,

            EaseType.InElastic => t == 0f ? 0f : t == 1f ? 1f : -Pow(2f, 10f * t - 10f) * Sin((t * 10f - 10.75f) * ((2f * PI) / 3f)),
            EaseType.OutElastic => t == 0f ? 0f : t == 1f ? 1f : Pow(2f, -10f * t) * Sin((t * 10f - 0.75f) * ((2f * PI) / 3f)) + 1f,
            EaseType.InOutElastic => t == 0f ? 0f : t == 1f ? 1f : t < 0.5f ? -(Pow(2f, 20f * t - 10f) * Sin((20f * t - 11.125f) * ((2f * PI) / 4.5f))) / 2f : (Pow(2f, -20f * t + 10f) * Sin((20f * t - 11.125f) * ((2f * PI) / 4.5f))) / 2f + 1f,

            EaseType.InBack => (1.70158f + 1f) * t * t * t - 1.70158f * t * t,
            EaseType.OutBack => 1f + (1.70158f + 1f) * Pow(t - 1f, 3f) + 1.70158f * Pow(t - 1f, 2f),
            EaseType.InOutBack => t < 0.5f ? (Pow(2f * t, 2f) * (((1.70158f * 1.525f) + 1f) * 2f * t - (1.70158f * 1.525f))) / 2f : (Pow(2f * t - 2f, 2f) * (((1.70158f * 1.525f) + 1f) * (t * 2f - 2f) + (1.70158f * 1.525f)) + 2f) / 2f,

            EaseType.InBounce => 1f - EaseOutBounce(1f - t),
            EaseType.OutBounce => EaseOutBounce(t),
            EaseType.InOutBounce => t < 0.5f ? (1f - EaseOutBounce(1f - 2f * t)) / 2f : (1f + EaseOutBounce(2f * t - 1f)) / 2f,

            _ => t
        };
    }
}