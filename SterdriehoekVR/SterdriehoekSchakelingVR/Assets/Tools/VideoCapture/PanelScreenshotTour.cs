using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Sterdriehoek.Tutorial;
using UnityEngine;

/// <summary>
/// Hulpmiddel, geen deel van de app: overloopt in play mode alle tutorialschermen
/// (mode "tutorial") of alle uitlegpanelen van de MainScene (mode "hints") en maakt van
/// elk scherm een recht-van-voor screenshot, in het Nederlands en het Frans.
/// Voeg toe aan een leeg GameObject in play mode; het verwijdert zichzelf als het klaar is.
/// </summary>
public class PanelScreenshotTour : MonoBehaviour
{
    public static bool Done;
    public static string Status = "idle";

    public string mode = "tutorial";
    public string outDir = "";
    public int width = 1600;
    public int height = 1000;
    [Tooltip("Wachttijd na elke wijziging zodat de video een beeld toont (s).")]
    public float settle = 2.5f;
    public float fieldOfView = 35f;
    [Tooltip("Ruimte rond het paneel (1 = krap).")]
    public float margin = 1.12f;

    const BindingFlags Priv = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    Camera _cam;
    readonly List<string> _log = new List<string>();

    void Start()
    {
        Done = false;
        Status = "bezig";
        var main = Camera.main;
        var go = new GameObject("__ShotCam");
        _cam = go.AddComponent<Camera>();
        if (main != null) _cam.CopyFrom(main);
        _cam.stereoTargetEye = StereoTargetEyeMask.None;
        _cam.fieldOfView = fieldOfView;
        _cam.nearClipPlane = 0.02f;
        _cam.enabled = false;
        StartCoroutine(mode == "hints" ? Hints() : Tutorial());
    }

    // ---------------------------------------------------------------- tutorial

    IEnumerator Tutorial()
    {
        var tm = FindFirstObjectByType<TutorialManager>(FindObjectsInactive.Include);
        var type = typeof(TutorialManager);
        var help = (GameObject)type.GetField("_helpPanel", Priv).GetValue(tm);
        var lang = (GameObject)type.GetField("_languagePanel", Priv).GetValue(tm);
        var panel = (GameObject)type.GetField("_tutorialPanel", Priv).GetValue(tm);
        var root = (Transform)type.GetField("_panelRoot", Priv).GetValue(tm);
        var showStep = type.GetMethod("ShowStep", Priv);
        var stepsField = type.GetField("_activeSteps", Priv);
        var voice = (AudioSource)type.GetField("_voiceSource", Priv).GetValue(tm);

        // stil: geen stemmen tijdens het fotograferen
        if (voice != null) voice.mute = true;

        yield return new WaitForSeconds(settle);
        yield return Shot(help, "Tutorial/00_uitlegpaneel_NL-FR");

        tm.ContinueFromHelp();
        yield return new WaitForSeconds(1f);
        yield return Shot(lang, "Tutorial/01_taalkeuze_NL-FR");

        string[] langs = { "NL", "FR" };
        for (int l = 0; l < 2; l++)
        {
            bool fr = l == 1;
            tm.PickLanguage(fr);
            if (voice != null) voice.mute = true;
            var steps = (IList)stepsField.GetValue(tm);
            for (int i = 0; i < steps.Count; i++)
            {
                showStep.Invoke(tm, new object[] { i });
                if (voice != null) voice.mute = true;
                yield return new WaitForSeconds(1.2f + settle);   // paneel verplaatst zich en video start
                string name = ((string)steps[i].GetType().GetField("name").GetValue(steps[i])).Replace(' ', '_');
                yield return Shot(panel, "Tutorial/" + langs[l] + "/" + (i + 2).ToString("00") + "_stap_" + name);

                // het oefenpaneel hoort bij sommige stappen (knop, toetsenbord)
                var console = GameObject.Find("PracticeConsole");
                if (console != null)
                {
                    foreach (Transform page in console.GetComponentsInChildren<Transform>())
                    {
                        if (page.parent == null || !page.name.EndsWith("Page") || !page.gameObject.activeInHierarchy) continue;
                        yield return Shot(console, "Tutorial/" + langs[l] + "/" + (i + 2).ToString("00") + "_stap_" + name + "_oefenpaneel");
                        break;
                    }
                }
            }
            if (!fr)
            {
                // terug naar de taalkeuze voor de Franse ronde
                lang.SetActive(true);
                panel.SetActive(false);
            }
        }
        if (voice != null) voice.mute = false;
        Finish();
    }

    // ---------------------------------------------------------------- hints

    IEnumerator Hints()
    {
        var hp = FindFirstObjectByType<StepHintPanel>(FindObjectsInactive.Include);
        var type = typeof(StepHintPanel);
        var hints = (IList)type.GetField("_hints", Priv).GetValue(hp);
        var panel = (GameObject)type.GetField("_panel", Priv).GetValue(hp);
        var show = type.GetMethod("Show", Priv);
        var voice = (AudioSource)type.GetField("_voiceSource", Priv).GetValue(hp);
        var lm = LanguageManager.LanguageManagerSingleton;
        // eerst de vertalingen laten inladen, anders overschrijft de opgeslagen taal onze keuze
        float until = Time.time + 10f;
        while (lm != null && !lm.IsLoaded && Time.time < until) yield return null;
        yield return new WaitForSeconds(1f);

        string[] langs = { "NL", "FR" };
        for (int l = 0; l < 2; l++)
        {
            if (lm != null) lm.LanguageButton(l == 1);
            yield return new WaitForSeconds(0.5f);
            for (int i = 0; i < hints.Count; i++)
            {
                // het paneel mag tijdens de rondgang zelf geen uitleg openen
                foreach (var h in hints) h.GetType().GetField("alreadyShown").SetValue(h, true);
                var titleText = (TMPro.TMP_Text)type.GetField("_titleText", Priv).GetValue(hp);
                string titleKey = (string)hints[i].GetType().GetField("titleKey").GetValue(hints[i]);
                string want = lm != null ? lm.GetTranslation(titleKey) : titleKey;
                for (int tries = 0; tries < 4; tries++)
                {
                    show.Invoke(hp, new[] { hints[i] });
                    if (voice != null) voice.mute = true;
                    yield return new WaitForSeconds(settle);
                    if (titleText == null || titleText.text == want) break;
                }
                if (titleText != null && titleText.text != want) _log.Add("LET OP: titel '" + titleText.text + "' i.p.v. '" + want + "'");
                string name = ((string)hints[i].GetType().GetField("name").GetValue(hints[i])).Replace(' ', '_');
                yield return Shot(panel, "MainScene/" + langs[l] + "/" + (i + 1).ToString("00") + "_" + name);
            }
            hp.Close();
        }
        if (voice != null) voice.mute = false;
        Finish();
    }

    // ---------------------------------------------------------------- foto

    IEnumerator Shot(GameObject target, string relPath)
    {
        yield return new WaitForEndOfFrame();
        if (target == null || !target.activeInHierarchy) { _log.Add("OVERGESLAGEN " + relPath); yield break; }

        // stralen van de (stilstaande) controllers zouden dwars door het paneel lopen
        foreach (var lr in FindObjectsByType<LineRenderer>(FindObjectsSortMode.None)) lr.enabled = false;
        // de stilstaande editor-controllers en hun labels staan anders voor het paneel
        foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (tr.name == "Lazy Tooltip") { tr.gameObject.SetActive(false); continue; }
            if (!tr.name.Contains("Controller") || tr.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>() == null) continue;
            foreach (var r in tr.GetComponentsInChildren<Renderer>()) r.enabled = false;
        }

        // grootte en richting van het paneel bepalen
        var rt = target.GetComponent<RectTransform>();
        Vector3 center; Vector3 normal; float w, h;
        if (rt != null)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            center = (c[0] + c[2]) * 0.5f;
            w = (c[3] - c[0]).magnitude;
            h = (c[1] - c[0]).magnitude;
            normal = rt.forward;
        }
        else
        {
            var b = new Bounds(target.transform.position, Vector3.zero);
            foreach (var r in target.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            center = b.center; w = Mathf.Max(b.size.x, b.size.z); h = b.size.y;
            normal = target.transform.forward;
        }

        float aspect = (float)width / height;
        float halfV = fieldOfView * 0.5f * Mathf.Deg2Rad;
        float halfH = Mathf.Atan(Mathf.Tan(halfV) * aspect);
        float dist = Mathf.Max((h * 0.5f) / Mathf.Tan(halfV), (w * 0.5f) / Mathf.Tan(halfH)) * margin;

        _cam.transform.position = center - normal * dist;
        _cam.transform.rotation = Quaternion.LookRotation(normal, target.transform.up);
        _cam.aspect = aspect;

        var rtex = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        rtex.antiAliasing = 4;
        _cam.targetTexture = rtex;
        _cam.Render();
        _cam.targetTexture = null;
        RenderTexture.active = rtex;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        rtex.Release();

        string path = Path.Combine(outDir, relPath + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Destroy(tex);
        _log.Add(relPath);
        Status = "gemaakt: " + _log.Count;
    }

    void Finish()
    {
        File.WriteAllLines(Path.Combine(outDir, "_log_" + mode + ".txt"), _log.ToArray());
        Status = "klaar (" + _log.Count + ")";
        Done = true;
        if (_cam != null) Destroy(_cam.gameObject);
        Destroy(gameObject);
    }
}
