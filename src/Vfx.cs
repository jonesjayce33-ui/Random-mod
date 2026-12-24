using TMPro;
using UnityEngine;

namespace BladeCombo
{
    // All effects are generated in code, so no asset bundle is needed.
    public static class Vfx
    {
        static Material material;

        static Material Mat()
        {
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default");
            if (shader != null) material = new Material(shader);
            return material;
        }

        public static void Burst(Vector3 point, Color color, int tier)
        {
            GameObject root = new GameObject("BladeComboBurst");
            root.transform.position = point;
            BurstAnim anim = root.AddComponent<BurstAnim>();
            anim.tier = tier;

            anim.flash = root.AddComponent<Light>();
            anim.flash.type = LightType.Point;
            anim.flash.color = color;
            anim.flash.range = 1f + tier * 0.6f;

            Material mat = Mat();
            if (mat == null) return; // light flash only

            anim.ring = Line(root, mat, color, 33);
            anim.ring.loop = true;

            anim.sparks = new LineRenderer[tier * 6];
            anim.directions = new Vector3[anim.sparks.Length];
            for (int i = 0; i < anim.sparks.Length; i++)
            {
                anim.sparks[i] = Line(root, mat, color, 2);
                anim.directions[i] = Random.onUnitSphere;
            }
        }

        static LineRenderer Line(GameObject root, Material mat, Color color, int points)
        {
            GameObject child = new GameObject("line");
            child.transform.SetParent(root.transform, false);
            LineRenderer line = child.AddComponent<LineRenderer>();
            line.sharedMaterial = mat;
            line.positionCount = points;
            line.useWorldSpace = false;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            line.SetPropertyBlock(block);
            line.startColor = line.endColor = color;
            line.widthMultiplier = 0f;
            return line;
        }

        public static void Label(Vector3 point, string text, Color color, int tier)
        {
            GameObject go = new GameObject("BladeComboLabel");
            go.transform.position = point + Vector3.up * 0.25f;
            TextMeshPro label = go.AddComponent<TextMeshPro>();
            label.text = text;
            label.color = color;
            label.fontSize = 1f + tier * 0.25f;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(3f, 0.5f);
            go.AddComponent<LabelAnim>();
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
            if (ring == null) return;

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

    public class LabelAnim : MonoBehaviour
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
