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

        // de volgende scene laadt al op de achtergrond terwijl de film speelt
        nextLoad = SceneManager.LoadSceneAsync(nextScene);
        if (nextLoad != null) nextLoad.allowSceneActivation = false;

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

        if (nextLoad != null) nextLoad.allowSceneActivation = true;
        else SceneManager.LoadSceneAsync(nextScene);
    }

    void MakeFade()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.name = "IntroFade";
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, cam.nearClipPlane + 0.1f);
        quad.transform.localScale = new Vector3(4f, 4f, 1f);
        var rend = quad.GetComponent<Renderer>();
        fadeMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        fadeMat.SetFloat("_Surface", 1f);
        fadeMat.SetFloat("_ZWrite", 0f);
        fadeMat.SetFloat("_Cull", 0f);
        fadeMat.SetFloat("_SrcBlend", 5f);
        fadeMat.SetFloat("_DstBlend", 10f);
        fadeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        fadeMat.renderQueue = 4000;
        rend.sharedMaterial = fadeMat;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
    }

    void SetFade(float a)
    {
        if (fadeMat != null) fadeMat.SetColor("_BaseColor", new Color(0f, 0f, 0f, a));
    }
}
