using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Plays the intro films one after another on the wrap-around screen (RTC first, then BEHVA),
/// then loads the language menu. The films cannot be skipped. Each film fades in from black
/// and fades out to black (and silence) at its end.
/// </summary>
public class IntroSceneController : MonoBehaviour
{
    public VideoPlayer video;
    public AudioSource audioSource;
    [Tooltip("Played in this order. If empty, the clip already on the VideoPlayer is played.")]
    public VideoClip[] clips;
    public string nextScene = "Language";
    public float fadeIn = 1.4f;
    public float fadeOut = 1.2f;
    [Tooltip("Seconds of darkness between two films.")]
    public float gap = 0.5f;
    [Tooltip("Objects (controllers, rays, locomotion) switched off so the viewer just watches.")]
    public GameObject[] disableDuringIntro;

    Material fadeMat;
    bool ended;
    bool failed;

    AsyncOperation nextLoad;

    void Awake()
    {
        // meteen beginnen met laden, zodat de film niet op zich laat wachten
        if (video != null && clips != null && clips.Length > 0) { video.clip = clips[0]; video.Prepare(); }
    }

    IEnumerator Start()
    {
        foreach (var g in disableDuringIntro)
            if (g != null) g.SetActive(false);

        MakeFade();
        SetFade(1f);

        // De volgende scene pas na de film laden: op een headset laat achtergrondladen
        // de film haperen (zwart beeld) en het beeld verspringen.

        if (audioSource != null)
        {
            video.audioOutputMode = VideoAudioOutputMode.AudioSource;
            video.EnableAudioTrack(0, true);
            video.SetTargetAudioSource(0, audioSource);
        }
        video.errorReceived += (v, msg) => { Debug.LogWarning("Intro video error: " + msg); failed = true; };
        video.loopPointReached += v => ended = true;

        var list = (clips != null && clips.Length > 0) ? clips : new[] { video.clip };
        float volume = audioSource != null ? audioSource.volume : 1f;

        for (int i = 0; i < list.Length; i++)
        {
            ended = false;
            failed = false;
            if (video.clip != list[i] || !video.isPrepared) { video.clip = list[i]; video.Prepare(); }
            if (audioSource != null) audioSource.volume = volume;
            float timeout = 10f;
            while (!video.isPrepared && !failed && timeout > 0f) { timeout -= Time.unscaledDeltaTime; yield return null; }
            if (!video.isPrepared) continue;   // skip a film that cannot be loaded, carry on with the next

            if (i > 0) yield return new WaitForSeconds(gap);
            video.Play();
            for (float t = 0f; t < fadeIn; t += Time.unscaledDeltaTime)
            {
                SetFade(1f - Mathf.SmoothStep(0f, 1f, t / fadeIn));
                yield return null;
            }
            SetFade(0f);

            while (!ended && !failed) yield return null;

            for (float t = 0f; t < fadeOut; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / fadeOut);
                SetFade(k);
                if (audioSource != null) audioSource.volume = volume * (1f - k);
                yield return null;
            }
            SetFade(1f);
            video.Stop();
        }

        nextLoad = SceneManager.LoadSceneAsync(nextScene);
    }

    // Vroeger hing hier een half doorzichtig zwart vlak voor de camera. Op de headset ontbrak
    // daarvoor de doorzichtige shadervariant, waardoor het vlak volledig zwart bleef terwijl de
    // film speelde. Nu vervaagt het filmdoek zelf (en het licht dat het afgeeft): ondoorzichtige
    // materialen, dus geen speciale shadervariant nodig.
    [Tooltip("Renderers van het filmdoek en zijn weerspiegeling; leeg = automatisch zoeken.")]
    public Renderer[] fadeRenderers;
    public ScreenAmbientLight ambientLight;

    MaterialPropertyBlock fadeBlock;
    Color[] baseColors;

    void MakeFade()
    {
        if (fadeRenderers == null || fadeRenderers.Length == 0)
        {
            var list = new System.Collections.Generic.List<Renderer>();
            foreach (var n in new[] { "Cinema Screen", "Screen Reflection" })
            {
                var go = GameObject.Find(n);
                if (go != null && go.GetComponent<Renderer>() != null) list.Add(go.GetComponent<Renderer>());
            }
            fadeRenderers = list.ToArray();
        }
        if (ambientLight == null) ambientLight = FindFirstObjectByType<ScreenAmbientLight>();

        fadeBlock = new MaterialPropertyBlock();
        baseColors = new Color[fadeRenderers.Length];
        for (int i = 0; i < fadeRenderers.Length; i++)
        {
            var m = fadeRenderers[i].sharedMaterial;
            baseColors[i] = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
        }
    }

    /// <summary>0 = volledig zichtbaar, 1 = zwart.</summary>
    void SetFade(float a)
    {
        float k = 1f - Mathf.Clamp01(a);
        if (fadeRenderers != null)
            for (int i = 0; i < fadeRenderers.Length; i++)
            {
                if (fadeRenderers[i] == null) continue;
                fadeRenderers[i].GetPropertyBlock(fadeBlock);
                var c = baseColors[i] * k; c.a = 1f;
                fadeBlock.SetColor("_BaseColor", c);
                fadeRenderers[i].SetPropertyBlock(fadeBlock);
            }
        if (ambientLight != null) ambientLight.brightness = k;
    }
}
