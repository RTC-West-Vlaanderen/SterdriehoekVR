using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Spills the colour of the film onto the room: a row of point lights in front of the screen
/// takes the average colour of the matching slice of the video, so the floor glows with the picture.
/// </summary>
public class ScreenAmbientLight : MonoBehaviour
{
    public RenderTexture source;
    public Light[] lights;               // left -> right
    public float intensityScale = 2.2f;
    public float smoothing = 6f;
    public float interval = 0.08f;
    [Tooltip("Wordt door de intro gebruikt om het licht mee te laten vervagen (0..1).")]
    [HideInInspector] public float brightness = 1f;

    const int W = 10, H = 4;
    RenderTexture small;
    Color[] target;
    float next;
    bool pending;

    void Start()
    {
        small = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear, useMipMap = false };
        small.Create();
        target = new Color[lights.Length];
        for (int i = 0; i < target.Length; i++) target[i] = Color.black;
    }

    void OnDestroy() { if (small != null) small.Release(); }

    void Update()
    {
        if (source != null && !pending && Time.unscaledTime >= next)
        {
            next = Time.unscaledTime + interval;
            Graphics.Blit(source, small);
            pending = true;
            AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, OnReadback);
        }
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            var c = Color.Lerp(lights[i].color, target[i], 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            lights[i].color = new Color(c.r, c.g, c.b, 1f);
            float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            lights[i].intensity = lum * intensityScale * brightness;
        }
    }

    void OnReadback(AsyncGPUReadbackRequest req)
    {
        pending = false;
        if (req.hasError || target == null) return;
        var data = req.GetData<Color32>();
        for (int l = 0; l < lights.Length; l++)
        {
            int x0 = l * W / lights.Length, x1 = Mathf.Max(x0 + 1, (l + 1) * W / lights.Length);
            float r = 0, g = 0, b = 0; int n = 0;
            for (int y = 0; y < H; y++)
                for (int x = x0; x < x1; x++)
                {
                    var p = data[y * W + x];
                    r += p.r; g += p.g; b += p.b; n++;
                }
            target[l] = new Color(r / n / 255f, g / n / 255f, b / n / 255f);
        }
    }
}
