using UnityEngine;

namespace BladeCombo
{
    // All effects are drawn in code with lights and lines, so no asset bundle or font is needed.
    public static partial class Vfx
    {
        static Material material;

        static Material Mat()
        {
            if (material != null) return material;
            Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null) material = new Material(shader);
            Debug.Log("[BladeCombo] shader: " + (shader != null ? shader.name : "none"));
            return material;
        }

        public static LineRenderer Line(Transform parent, Color color, float width, int points)
        {
            var child = new GameObject("Line");
            child.transform.SetParent(parent, false);
            var line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = points;
            line.widthMultiplier = width;
            if (Mat() != null) line.material = material;
            line.startColor = line.endColor = color;
            return line;
        }

        public static void Burst(Vector3 point, Color color, int tier)
        {
            var root = new GameObject("BladeComboBurst");
            root.transform.position = point;
            root.transform.localScale = Vector3.one * Mathf.Clamp(Config.EffectSize, 0.2f, 3f);
            var anim = root.AddComponent<BurstAnim>();
            anim.tier = tier;
            anim.flash = root.AddComponent<Light>();
            anim.flash.type = LightType.Point;
            anim.flash.color = color;
            anim.flash.range = (1f + tier * 0.6f) * Config.EffectSize;

            anim.ring = Line(root.transform, color, 0f, 32);
            anim.ring.loop = true;
            anim.sparks = new LineRenderer[tier * 6];
            anim.directions = new Vector3[anim.sparks.Length];
            for (int i = 0; i < anim.sparks.Length; i++)
            {
                anim.sparks[i] = Line(root.transform, color, 0f, 2);
                anim.directions[i] = Random.onUnitSphere;
            }
        }

        // Seven-segment digits: top, upper right, lower right, bottom, lower left, upper left, middle.
        static readonly string[] Digits = { "1111110", "0110000", "1101101", "1111001", "0110011", "1011011", "1011111", "1110000", "1111111", "1111011" };
        static readonly Vector2[] Corners =
        {
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, .5f), new Vector2(1, 0),
            new Vector2(0, 0), new Vector2(0, .5f)
        };
        static readonly int[,] Segments = { {0,1}, {1,2}, {2,3}, {3,4}, {4,5}, {5,0}, {5,2} };

        public static void Number(Vector3 point, int number, Color color, int tier)
        {
            var root = new GameObject("BladeComboNumber");
            root.transform.position = point + Vector3.up * 0.25f;
            root.AddComponent<NumberAnim>();

            string text = number.ToString();
            float height = 0.09f + tier * 0.02f, width = height * 0.55f, step = width * 1.4f;
            float left = -(text.Length * step - (step - width)) * 0.5f;
            for (int d = 0; d < text.Length; d++)
                for (int s = 0; s < 7; s++)
                {
                    if (Digits[text[d] - '0'][s] != '1') continue;
                    var line = Line(root.transform, color, height * 0.1f, 2);
                    for (int end = 0; end < 2; end++)
                    {
                        Vector2 corner = Corners[Segments[s, end]];
                        line.SetPosition(end, new Vector3(left + d * step + corner.x * width, corner.y * height, 0f));
                    }
                }
        }
    }

    public class BurstAnim : MonoBehaviour
    {
        const float Life = 0.35f;
        public int tier;
        public Light flash;
        public LineRenderer ring;
        public LineRenderer[] sparks;
        public Vector3[] directions;
        float age;

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float t = age / Life;
            if (t >= 1f) { Destroy(gameObject); return; }
            float fade = 1f - t;
            flash.intensity = fade * (1.5f + tier);

            Camera cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);

            float radius = t * (0.15f + tier * 0.1f);
            ring.widthMultiplier = 0.02f * fade;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
            }
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i].widthMultiplier = 0.012f * fade;
                sparks[i].SetPosition(0, directions[i] * radius);
                sparks[i].SetPosition(1, directions[i] * (radius + 0.12f * fade));
            }
        }
    }

    public class NumberAnim : MonoBehaviour
    {
        float age;

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= 0.8f) { Destroy(gameObject); return; }
            transform.position += Vector3.up * (0.3f * Time.unscaledDeltaTime);
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
