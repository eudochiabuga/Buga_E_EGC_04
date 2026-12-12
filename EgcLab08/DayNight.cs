using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using OpenTK.Mathematics;

namespace Egc
{
    public static class DayNight
    {
        private static float Smooth(float a, float b, float x)
        {
            float t = Math.Clamp((x - a) / (b - a), 0.0f, 1.0f);
            return t * t * (3.0f - 2.0f * t);
        }

        public static Vector3 ToSun(float phase)
        {
            float angle = MathHelper.TwoPi * (phase - 0.25f);
            return Vector3.Normalize(new Vector3(MathF.Cos(angle), MathF.Sin(angle), 0.3f));

        }

        public static float Elevation(float phase) => ToSun(phase).Y;

        public static float DayFactor(float phase) => Smooth(-0.1f, 0.25f, Elevation(phase));

        public static Vector3 SunColor(float phase)
        {
            float e = MathF.Max(Elevation(phase), 0.0f);
            float warmth = 1.0f - Smooth(0.0f, 0.45f, e);
            Vector3 white = new(1.00f, 0.96f, 0.90f);
            Vector3 warm = new(1.00f, 0.45f, 0.15f);
            return Vector3.Lerp(white, warm, warmth) * DayFactor(phase);
        }

        public static Vector3 Ambient(float phase)
        {
            Vector3 night = new(0.02f, 0.03f, 0.08f);
            Vector3 day = new(0.25f, 0.30f, 0.36f);
            return Vector3.Lerp(night, day, DayFactor(phase));
        }

        public static Color4 Sky(float phase)
        {
            float day = DayFactor(phase);
            float e = MathF.Max(Elevation(phase), 0.0f);
            float warmth = (1.0f - Smooth(0.0f, 0.45f, e)) * day;


            Vector3 night = new(0.01f, 0.015f, 0.04f);
            Vector3 daySky = new(0.45f, 0.65f, 0.90f);
            Vector3 dusk = new(0.90f, 0.50f, 0.35f);

            Vector3 c = Vector3.Lerp(night, daySky, day);
            c = Vector3.Lerp(c, dusk, warmth * 0.6f);
            return new Color4(c.X, c.Y, c.Z, 1.0f);
        }

        public static float PhaseFromHour(float hour) => hour / 24.0f;
    }
}
