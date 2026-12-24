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

        // Effects are built once and reused, so hits do not create garbage on the headset.
        const int PoolSize = 4, MaxSparks = 36;
        static readonly BurstAnim[] bursts = new BurstAnim[PoolSize];
        static int nextBurst;

        public static void Burst(Vector3 point, Color color, int tier)
        {
            int i = nextBurst = (nextBurst + 1) % PoolSize;
            BurstAnim anim = bursts[i];
            if (anim == null) // first use, or destroyed by a level change
            {
                var root = new GameObject("BladeComboBurst");
                anim = bursts[i] = root.AddComponent<BurstAnim>();
                anim.ring = Line(root.transform, color, 0f, 32);
                anim.ring.loop = true;
                for (int s = 0; s < MaxSparks; s++) anim.sparks[s] = Line(root.transform, color, 0f, 2);
            }
            anim.transform.position = point;
            anim.transform.localScale = Vector3.one * Mathf.Clamp(Config.EffectSize, 0.2f, 3f);
            anim.Play(color, tier, Mathf.Min(Mathf.RoundToInt(tier * 6 * Config.SparkAmount), MaxSparks));
        }

        // Seven-segment digits: top, upper right, lower right, bottom, lower left, upper left, middle.
        static readonly string[] Digits = { "1111110", "0110000", "1101101", "1111001", "0110011", "1011011", "1011111", "1110000", "1111111", "1111011" };
        static readonly Vector2[] Corners =
        {
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, .5f), new Vector2(1, 0),
            new Vector2(0, 0), new Vector2(0, .5f)
        };
        static readonly int[,] Segments = { {0,1}, {1,2}, {2,3}, {3,4}, {4,5}, {5,0}, {5,2} };

        static readonly NumberAnim[] numbers = new NumberAnim[PoolSize];
        static int nextNumber;

        public static void Number(Vector3 point, int number, Color color, int tier)
        {
            int i = nextNumber = (nextNumber + 1) % PoolSize;
            NumberAnim anim = numbers[i];
            if (anim == null)
            {
                var root = new GameObject("BladeComboNumber");
                anim = numbers[i] = root.AddComponent<NumberAnim>();
                for (int s = 0; s < anim.lines.Length; s++) anim.lines[s] = Line(root.transform, color, 0f, 2);
            }
            anim.transform.position = point + Vector3.up * 0.25f;

            string text = Mathf.Min(number, 999).ToString();
            float height = 0.09f + tier * 0.02f, width = height * 0.55f, step = width * 1.4f;
            float left = -(text.Length * step - (step - width)) * 0.5f;
            int used = 0;
            for (int d = 0; d < text.Length; d++)
                for (int s = 0; s < 7; s++)
                {
                    if (Digits[text[d] - '0'][s] != '1') continue;
                    var line = anim.lines[used++];
                    line.widthMultiplier = height * 0.1f;
                    line.startColor = line.endColor = color;
                    for (int end = 0; end < 2; end++)
                    {
                        Vector2 corner = Corners[Segments[s, end]];
                        line.SetPosition(end, new Vector3(left + d * step + corner.x * width, corner.y * height, 0f));
                    }
                }
            for (; used < anim.lines.Length; used++) anim.lines[used].widthMultiplier = 0f;
            anim.Play();
        }
    }

    public class BurstAnim : MonoBehaviour
    {
        const float Life = 0.35f;
        public LineRenderer ring;
        public readonly LineRenderer[] sparks = new LineRenderer[36];
        readonly Vector3[] directions = new Vector3[36];
        Light flash;
        int tier, count;
        float age;

        public void Play(Color color, int newTier, int newCount)
        {
            tier = newTier;
            count = newCount;
            age = 0f;
            ring.startColor = ring.endColor = color;
            ring.widthMultiplier = 0f;
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i].startColor = sparks[i].endColor = color;
                sparks[i].widthMultiplier = 0f;
                directions[i] = Random.onUnitSphere;
            }
            // Real-time lights are costly on Quest, so they are off unless asked for.
            if (Config.EffectLights && flash == null)
            {
                flash = gameObject.AddComponent<Light>();
                flash.type = LightType.Point;
            }
            if (flash != null)
            {
                flash.color = color;
                flash.range = (1f + tier * 0.6f) * Config.EffectSize;
                flash.intensity = 0f;
            }
            gameObject.SetActive(true);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float t = age / Life;
            if (t >= 1f) { gameObject.SetActive(false); return; }
            float fade = 1f - t;
            if (flash != null) flash.intensity = Config.EffectLights ? fade * (1.5f + tier) : 0f;

            Camera cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);

            float radius = t * (0.15f + tier * 0.1f);
            ring.widthMultiplier = 0.02f * fade;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
            }
            for (int i = 0; i < count; i++)
            {
                sparks[i].widthMultiplier = 0.012f * fade;
                sparks[i].SetPosition(0, directions[i] * radius);
                sparks[i].SetPosition(1, directions[i] * (radius + 0.12f * fade));
            }
        }
    }

    public class NumberAnim : MonoBehaviour
    {
        public readonly LineRenderer[] lines = new LineRenderer[21];
        float age;

        public void Play() { age = 0f; Face(); gameObject.SetActive(true); }

        void Face()
        {
            Camera cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= 0.8f) { gameObject.SetActive(false); return; }
            transform.position += Vector3.up * (0.3f * Time.unscaledDeltaTime);
            Face();
        }
    }
}
