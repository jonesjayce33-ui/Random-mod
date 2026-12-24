using System.Collections.Generic;
using UnityEngine;

namespace BladeCombo
{
    public static partial class Vfx
    {
        // Blue, then purple, then red as the combo grows.
        public static Color ComboColor(int count)
        {
            if (Hex(Config.SparkColor, out Color custom)) return custom;
            if (count >= 9) return new Color(1f, 0.08f, 0.08f);
            if (count >= 5) return new Color(0.7f, 0.2f, 1f);
            return new Color(0.2f, 0.65f, 1f);
        }

        // Reads #RRGGBB from the settings; "auto" or anything else keeps the built-in colours.
        static bool Hex(string text, out Color color)
        {
            color = Color.white;
            if (text == null || text.Length != 7 || text[0] != '#') return false;
            if (!int.TryParse(text.Substring(1), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out int v)) return false;
            color = new Color((v >> 16 & 255) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f);
            return true;
        }

        static AudioClip thud;

        // A deep impact sound for finishers, generated in code.
        public static void Thud(Vector3 point)
        {
            if (thud == null)
            {
                const int rate = 22050;
                var data = new float[rate * 2 / 5];
                var random = new System.Random(3);
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)rate;
                    float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                    data[i] = Mathf.Clamp(Mathf.Sin(t * 2f * Mathf.PI * (90f - t * 100f)) * Mathf.Exp(-t * 9f) + noise * 0.5f * Mathf.Exp(-t * 45f), -1f, 1f);
                }
                thud = AudioClip.Create("BladeComboThud", data.Length, 1, rate, false);
                thud.SetData(data, 0);
            }
            AudioSource.PlayClipAtPoint(thud, point, 1f);
        }

        static Vector3[] Jagged(Vector3 from, Vector3 to, int points, float jitter)
        {
            var path = new Vector3[points];
            for (int i = 0; i < points; i++)
            {
                path[i] = Vector3.Lerp(from, to, i / (points - 1f));
                if (i > 0 && i < points - 1) path[i] += Random.insideUnitSphere * jitter;
            }
            return path;
        }

        public static void Bolt(Vector3 target, Vector3 hand)
        {
            var color = new Color(0.55f, 0.8f, 1f);
            var root = new GameObject("BladeComboBolt");
            var anim = root.AddComponent<BoltAnim>();
            anim.flash = root.AddComponent<Light>();
            anim.flash.type = LightType.Point;
            anim.flash.color = color;
            anim.flash.range = 9f;
            root.transform.position = target;

            Vector3 sky = Vector3.up * 14f;
            var main = Jagged(sky, Vector3.zero, 18, 0.45f);
            anim.Add(Line(root.transform, color, 0.16f, main.Length), main, 0.16f);
            anim.Add(Line(root.transform, Color.white, 0.05f, main.Length), main, 0.05f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 start = main[Random.Range(4, 15)];
                var branch = Jagged(start, start + Random.insideUnitSphere * 2.5f, 7, 0.25f);
                anim.Add(Line(root.transform, color, 0.04f, branch.Length), branch, 0.04f);
            }
            var arc = Jagged(hand - target, Vector3.zero, 12, 0.2f);
            anim.Add(Line(root.transform, color, 0.03f, arc.Length), arc, 0.03f);
            Burst(target, color, 4);
        }

        public static void Finish(Vector3 point, Finisher finisher)
        {
            Color color = finisher == Finisher.RisingDragon ? new Color(1f, 0.75f, 0.15f)
                : finisher == Finisher.Meteor ? new Color(1f, 0.35f, 0.05f)
                : finisher == Finisher.Flurry ? new Color(0.3f, 1f, 0.9f)
                : new Color(1f, 0.1f, 0.2f);
            if (Hex(Config.FinisherColor, out Color custom)) color = custom;
            Burst(point, color, 6);
            Burst(point, Color.white, 3);
            Burst(point, color, 2);
        }

        // A border of light at the edge of view. The camera itself is never moved, to avoid motion sickness.
        public static void ViewFlash(Color color, bool shake)
        {
            Camera head = Camera.main;
            if (head == null) return;
            var root = new GameObject("BladeComboFlash");
            root.transform.SetParent(head.transform, false);
            root.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            var line = Line(root.transform, new Color(color.r, color.g, color.b, 0.5f), 0.05f, 4);
            line.loop = true;
            line.SetPositions(new[] { new Vector3(-.36f, -.3f), new Vector3(.36f, -.3f), new Vector3(.36f, .3f), new Vector3(-.36f, .3f) });
            var anim = root.AddComponent<FlashAnim>();
            anim.line = line;
            anim.shake = shake;
        }

        // Ground breaking: rock chunks fly up and a flat shockwave spreads.
        public static void Slam(Vector3 floor)
        {
            if (!Config.Sparks) return;
            var root = new GameObject("BladeComboSlam");
            root.transform.position = floor + Vector3.up * 0.05f;
            var anim = root.AddComponent<SlamAnim>();
            var rock = new Color(0.45f, 0.38f, 0.32f);
            for (int i = 0; i < 14; i++)
            {
                float size = Random.Range(0.05f, 0.14f);
                var line = Line(root.transform, rock * Random.Range(0.7f, 1.3f), size, 2);
                line.SetPosition(1, Random.onUnitSphere * size);
                var side = Random.insideUnitCircle * 2.5f;
                anim.chunks.Add(line.transform);
                anim.velocities.Add(new Vector3(side.x, Random.Range(1.5f, 4f), side.y));
            }
            anim.ring = Line(root.transform, Color.white, 0.06f, 40);
            anim.ring.loop = true;
        }
    }

    public class FlashAnim : MonoBehaviour
    {
        public LineRenderer line;
        public bool shake;
        float age;

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= 0.2f) { Destroy(gameObject); return; }
            float fade = 1f - age / 0.2f;
            line.widthMultiplier = 0.05f * fade;
            if (shake) line.transform.localPosition = (Vector3)(Random.insideUnitCircle * (0.02f * fade));
        }
    }

    public class BoltAnim : MonoBehaviour
    {
        const float Life = 0.45f;
        public Light flash;
        readonly List<LineRenderer> lines = new List<LineRenderer>();
        readonly List<float> widths = new List<float>();
        float age;

        public void Add(LineRenderer line, Vector3[] path, float width)
        {
            line.SetPositions(path);
            lines.Add(line);
            widths.Add(width);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= Life) { Destroy(gameObject); return; }
            float fade = (1f - age / Life) * Random.Range(0.4f, 1f); // flicker
            flash.intensity = fade * 8f;
            for (int i = 0; i < lines.Count; i++) lines[i].widthMultiplier = widths[i] * fade;
        }
    }

    public class SlamAnim : MonoBehaviour
    {
        const float Life = 1.1f;
        public readonly List<Transform> chunks = new List<Transform>();
        public readonly List<Vector3> velocities = new List<Vector3>();
        public LineRenderer ring;
        float age;

        void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age >= Life) { Destroy(gameObject); return; }
            for (int i = 0; i < chunks.Count; i++)
            {
                velocities[i] += Vector3.down * (9.81f * dt);
                chunks[i].position += velocities[i] * dt;
                if (chunks[i].localPosition.y < 0f) velocities[i] = Vector3.zero;
            }
            float radius = age * 4f;
            ring.widthMultiplier = 0.06f * Mathf.Max(0f, 1f - age * 2.5f);
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }
        }
    }

    // Crackling energy around a hand while a combo is going.
    public class Aura
    {
        GameObject root;
        Light glow;
        readonly LineRenderer[] arcs = new LineRenderer[4];
        float nextFlicker;

        public void Show(Transform hand, int count)
        {
            if (hand == null || count < 2) { Destroy(); return; }
            Color color = Vfx.ComboColor(count);
            if (root == null)
            {
                root = new GameObject("BladeComboAura");
                if (Config.EffectLights)
                {
                    glow = root.AddComponent<Light>();
                    glow.type = LightType.Point;
                    glow.range = 0.8f;
                }
                for (int i = 0; i < arcs.Length; i++) arcs[i] = Vfx.Line(root.transform, color, 0.008f, 5);
            }
            root.transform.position = hand.position;
            if (glow != null)
            {
                glow.color = color;
                glow.intensity = Config.EffectLights ? 2f : 0f;
            }
            if (Time.time < nextFlicker) return;
            nextFlicker = Time.time + 0.06f;
            foreach (LineRenderer arc in arcs)
            {
                arc.startColor = arc.endColor = color;
                Vector3 p = Random.insideUnitSphere * 0.08f;
                for (int i = 0; i < arc.positionCount; i++)
                {
                    arc.SetPosition(i, p);
                    p += Random.insideUnitSphere * 0.06f;
                }
            }
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
            root = null;
        }
    }
}
