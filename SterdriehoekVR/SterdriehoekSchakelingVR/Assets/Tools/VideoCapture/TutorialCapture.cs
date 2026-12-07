using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

/// <summary>
/// Play-mode hulpmiddel om de instructievideo's van de tutorial op te nemen, in de scene
/// zelf, met de echte controllers en de echte omgeving. GEEN deel van de app: dit script
/// hangt alleen tijdens het opnemen in de scene.
///
/// Werkwijze (zelfde aanpak als de tutorialvideo van BEHVA VR):
/// - de TrackedPoseDriver van de controllers wordt uitgezet zodat we ze zelf kunnen bewegen;
/// - de knoppen van het controllermodel (trekker, grip, joystick) worden met de hand bediend;
/// - een aparte camera van 1920x1080 rendert elk beeld;
/// - de beelden worden als PNG weggeschreven en daarna met ffmpeg tot een mp4 geplakt.
/// </summary>
public class TutorialCapture : MonoBehaviour
{
    public static bool Done;
    public static string Status = "idle";

    [Header("Opname")]
    [Tooltip("Map waarin de PNG-beelden terechtkomen.")]
    public string outDir = "";
    [Tooltip("Welke opname: button, move, teleport, grab.")]
    public string shot = "button";
    public float duration = 7f;
    public int fps = 24;

    [Header("Camera (ooghoogte van de speler)")]
    public Vector3 camPos = new Vector3(0f, 1.6f, 0f);
    public Vector3 camEuler = new Vector3(3f, 0f, 0f);
    public float fieldOfView = 60f;

    [Header("Doelwit")]
    [Tooltip("Naam van het object waar de straal naartoe wijst.")]
    public string targetName = "";
    public Vector3 targetOffset = Vector3.zero;
    [Tooltip("Eigen richtpunt tonen. Uit laten staan als het doel al een eigen markering heeft, zoals een teleport-anchor.")]
    public bool showReticle = true;
    [Tooltip("Vast doelpunt in wereldcoördinaten gebruiken in plaats van een object op naam (handig als namen dubbel voorkomen).")]
    public bool useTargetWorld;
    public Vector3 targetWorld;
    [Tooltip("Teleporteren met de rechtercontroller, zoals in de app (links = vrij bewegen).")]
    public bool teleportRight = true;

    [Header("Camerarit (shot = flyover)")]
    [Tooltip("Punten waar de camera langs vliegt.")]
    public Vector3[] flyPath;
    [Tooltip("Punten waar de camera naar kijkt, één per punt van de rit.")]
    public Vector3[] flyLook;

    [Header("Close-up en camerabaan rond de controller")]
    public bool closeUp = true;
    [Tooltip("Wanneer de camera naar de controller toe komt.")]
    public float closeUpStart = 2.0f;
    [Tooltip("Wanneer de camera weer terug naar ooghoogte gaat.")]
    public float closeUpEnd = 7.0f;
    [Tooltip("Hoeveel graden de camera rond de controller draait tijdens de close-up.")]
    public float orbitDegrees = 170f;
    [Tooltip("Afstand van de camera tot de knop tijdens de close-up.")]
    public float orbitRadius = 0.26f;
    [Tooltip("Hoe hoog de camera boven de knop hangt tijdens de close-up.")]
    public float orbitHeight = 0.10f;
    [Tooltip("Hoe vaak de trekker ingedrukt wordt tijdens de close-up.")]
    public int pressCount = 3;

    [Header("Knopmarkering: de knop licht zelf op")]
    public bool showHighlight = true;
    public Color highlightColor = new Color(0.15f, 0.65f, 1f);
    [Tooltip("Grootte van het oplichtende vlak op de knop.")]
    public Vector3 glowScale = new Vector3(0.026f, 0.026f, 0.012f);
    [Tooltip("Verschuiving van het oplichtende vlak ten opzichte van het knopbot.")]
    public Vector3 glowLocalOffset = Vector3.zero;
    [Tooltip("Kanteling van het gloeivlak, zodat het mooi op het schuine trekkeroppervlak ligt.")]
    public float glowTiltX = 35f;
    [Tooltip("Bereik van het lampje dat de knop van binnenuit laat gloeien.")]
    public float glowLightRange = 0.09f;
    public float glowLightIntensity = 3.5f;

    [Header("Controllermodel")]
    [Tooltip("Pad naar een fbx/prefab dat het standaardmodel vervangt. Leeg = het model van de app zelf.")]
    public string controllerAssetPath = "";
    public string leftControllerAssetPath = "";
    [Tooltip("Welke controller is het onderwerp van de opname.")]
    public bool subjectIsLeft = false;
    [Tooltip("Naam van het bot of onderdeel dat als trekker beweegt.")]
    public string triggerBoneName = "SkinRTrigger";
    [Tooltip("Naam van het bot of onderdeel dat als joystick beweegt.")]
    public string stickBoneName = "SkinRJoystick";
    [Tooltip("Welke knop oplicht en beweegt. Leeg = dezelfde als de trekker.")]
    public string highlightBoneName = "";
    [Tooltip("Rotatie-as waarlangs die knop beweegt.")]
    public Vector3 pressAxis = new Vector3(-1f, 0f, 0f);
    [Tooltip("Hoeveel graden de knop draait bij volledige druk.")]
    public float pressDegrees = 16f;
    public Vector3 modelEuler = Vector3.zero;
    public float modelScale = 1f;
    [Tooltip("Materiaal voor de behuizing van het vervangen model.")]
    public string bodyMaterialPath = "";

    [Header("Voorwerp vastnemen, schroeven en plaatsen")]
    [Tooltip("Object dat de speler vastneemt, bijvoorbeeld de schroevendraaier.")]
    public string grabObjectName = "";
    [Tooltip("Positie van het voorwerp in de hand, in de richtingen van de controller.")]
    public Vector3 grabHoldOffset = new Vector3(0f, -0.02f, 0.06f);
    [Tooltip("Stand van het voorwerp in de hand.")]
    public Vector3 grabHoldEuler = Vector3.zero;
    [Tooltip("Waar het voorwerp naartoe gaat nadat het vastgenomen is, in wereldcoördinaten.")]
    public Vector3 grabMoveTo = Vector3.zero;
    [Tooltip("Object dat als doel dient: de schroef of de klem.")]
    public string placeTargetName = "";
    [Tooltip("De klem of schroef kort laten oplichten als teken dat het juist zit.")]
    public Color placeOkColor = new Color(0.2f, 1f, 0.35f);
    [Tooltip("Hoeveel slagen de pols draait bij het schroeven.")]
    public float screwTurns = 2f;
    [Tooltip("Richting en afstand waarin de schroef naar buiten komt.")]
    public Vector3 screwOutDirection = new Vector3(0f, 0.012f, 0f);

    [Tooltip("Objecten die tijdens de opname verborgen worden, bijvoorbeeld panelen die de leerling op dat moment al voorbij is.")]
    public string[] hideObjects;
    [Tooltip("Toon tijdens de opname de plaatshouder ('Video volgt') in de videovakken; uit = leeg donker vak.")]
    public bool showVideoPlaceholder = true;

    [Tooltip("Objecten die tijdens de opname juist zichtbaar gemaakt worden.")]
    public string[] showObjects;

    [Header("Toetsenreeks (shot \"keys\")")]
    [Tooltip("Objecten die na elkaar aangewezen en ingedrukt worden (invoerveld, toetsen, knoppen).")]
    public string[] keySequence;
    public float keyStart = 1.6f;
    public float keyInterval = 1.0f;
    [Tooltip("Naam van het toetsenbord dat na het openen op een vaste plek gezet wordt (leeg = niet verplaatsen).")]
    public string keyboardObjectName = "";
    public Vector3 keyboardPos;
    public Vector3 keyboardEuler;

    [Header("Testbeelden in plaats van een volledige opname")]
    public float[] testTimes;

    // 720p is ruim genoeg voor het videopaneel in de tutorial en houdt de
    // terugleesactie licht; 1080p per beeld was te zwaar voor de driver.
    [Header("Beeldformaat")]
    public int width = 1280;
    public int height = 720;
    [Tooltip("Kwaliteit van de tussenbeelden (jpg). Die worden daarna toch opnieuw gecodeerd naar h264.")]
    public int jpgQuality = 95;

    int W { get { return width; } }
    int H { get { return height; } }

    Camera vcam;
    RenderTexture rt;
    Texture2D tex;
    Transform rc, lc, subject, rTrigger, rStick, rGrip;
    Vector3 rTriggerOrig, rStickOrig;
    Quaternion camRot;
    Vector3 target;
    LineRenderer ray;
    Transform reticle;
    Transform glow;
    Renderer glowRenderer;
    Material glowMat;
    Light glowLight;
    Light fillLight;

    Transform grabObject, placeTarget;
    Vector3 grabStartPos, placeStartPos, grabMeshOffsetLocal, placeTargetOut = new Vector3(0f, 0f, 0.012f);
    Quaternion grabStartRot;
    Renderer placeRenderer;
    MaterialPropertyBlock placeBlock;
    Color placeOriginalColor = Color.white;

    bool pendingSave, requestSent;
    string pendingName;

    void Start() { StartCoroutine(Run()); }

    static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    IEnumerator Run()
    {
        Status = "setup";
        Done = false;
        Time.captureFramerate = fps;
        yield return null;

        camRot = Quaternion.Euler(camEuler);

        var xr = GameObject.Find("XR Origin Hands (XR Rig)").transform;

        // Zonder aangesloten headset zet de modality manager de controllers uit.
        // Voor de opname willen we ze net wél zien.
        var modality = xr.GetComponent<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>();
        if (modality != null) modality.enabled = false;

        rc = xr.Find("Camera Offset/Right Controller");
        lc = xr.Find("Camera Offset/Left Controller");
        rc.gameObject.SetActive(true);
        lc.gameObject.SetActive(true);

        // tracking uitzetten zodat wij de controllers besturen
        foreach (var t in new[] { rc, lc, xr.Find("Camera Offset/Main Camera") })
        {
            if (t == null) continue;
            var d = t.GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if (d != null) d.enabled = false;
        }

        // de ingebouwde interactors en hun stralen helemaal uitzetten;
        // we tekenen zelf één nette straal waar die nodig is
        foreach (var t in xr.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Teleport Interactor" || t.name == "Near-Far Interactor"
                || t.name == "Poke Interactor" || t.name == "Gaze Interactor")
                t.gameObject.SetActive(false);
        }
        foreach (var lv in xr.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.XRInteractorLineVisual>(true))
            lv.enabled = false;
        foreach (var lr in xr.GetComponentsInChildren<LineRenderer>(true))
            lr.enabled = false;

        // handen en tooltips verbergen, alleen de controllers tonen
        foreach (var n in new[] { "Camera Offset/Left Hand", "Camera Offset/Right Hand",
                                  "Camera Offset/Right Controller/Affordance Callouts Right",
                                  "Camera Offset/Left Controller/Affordance Callouts Left" })
        {
            var t = xr.Find(n);
            if (t != null) t.gameObject.SetActive(false);
        }

        // eventueel een ander controllermodel inzetten (bv. PICO 4 Ultra)
        if (!string.IsNullOrEmpty(controllerAssetPath))
        {
            SwapModel(rc, "Right Controller Visual", controllerAssetPath);
            string leftPath = string.IsNullOrEmpty(leftControllerAssetPath) ? controllerAssetPath : leftControllerAssetPath;
            SwapModel(lc, "Left Controller Visual", leftPath);
        }

        // knoppen van het rechtercontrollermodel zelf aansturen
        var animator = rc.GetComponentInChildren<ControllerAnimator>(true);
        if (animator != null)
        {
            var type = typeof(ControllerAnimator);
            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            rTrigger = (Transform)type.GetField("m_TriggerTransform", flags).GetValue(animator);
            rStick = (Transform)type.GetField("m_ThumbstickTransform", flags).GetValue(animator);
            rGrip = (Transform)type.GetField("m_GripTransform", flags).GetValue(animator);
            animator.enabled = false;
        }
        // het onderwerp van de opname: de controller waarvan we de knop tonen
        subject = subjectIsLeft ? lc : rc;

        // bij een vervangen model de botten op naam zoeken
        if (!string.IsNullOrEmpty(controllerAssetPath))
        {
            if (string.IsNullOrEmpty(highlightBoneName)) highlightBoneName = triggerBoneName;
            rTrigger = FindDeep(subject, highlightBoneName);
            rStick = FindDeep(subject, stickBoneName);
            if (rTrigger == null) Debug.LogWarning("[TutorialCapture] Knopbot '" + highlightBoneName + "' niet gevonden.");
        }

        if (rTrigger != null) rTriggerOrig = rTrigger.localEulerAngles;
        if (rStick != null) rStickOrig = rStick.localEulerAngles;

        // Eerst tonen en verbergen, dan pas het doelwit opzoeken: namen als
        // "Text Poke Button Special" komen op meerdere panelen voor, en we willen
        // die van het paneel dat in deze opname zichtbaar is.
        if (hideObjects != null)
            foreach (var n in hideObjects)
            {
                // alle objecten met deze naam (bv. meerdere tooltips), niet enkel het eerste
                int hidden = 0;
                foreach (var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (tr != null && tr.name == n && tr.gameObject.activeSelf) { tr.gameObject.SetActive(false); hidden++; }
                if (hidden == 0) Debug.LogWarning("[TutorialCapture] Te verbergen object niet gevonden: " + n);
            }
        if (showObjects != null)
            foreach (var n in showObjects)
            {
                var o = FindIncludingInactive(n);
                if (o != null) o.SetActive(true);
                else Debug.LogWarning("[TutorialCapture] Te tonen object niet gevonden: " + n);
            }
        yield return null;  // één frame zodat de panelen hun layout opbouwen

        // doelwit
        target = camPos + camRot * Vector3.forward * 2f;
        if (!string.IsNullOrEmpty(targetName))
        {
            var go = FindIncludingInactive(targetName);
            if (go != null) target = go.transform.position + targetOffset;
            else Debug.LogWarning("[TutorialCapture] Doelwit '" + targetName + "' niet gevonden.");
            Debug.Log("[TutorialCapture] Doelwit '" + targetName + "' op " + target.ToString("0.000"));
        }
        if (useTargetWorld) target = targetWorld;

        // geen video-in-video: panelen tonen tijdens de opname hun plaatshouder
        foreach (var vp in UnityEngine.Object.FindObjectsByType<UnityEngine.Video.VideoPlayer>(FindObjectsSortMode.None))
        {
            vp.Stop();
            vp.clip = null;
        }
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (t.name == "VideoPlaceholder") t.gameObject.SetActive(showVideoPlaceholder);

        // het voorwerp dat vastgenomen of geplaatst wordt
        if (!string.IsNullOrEmpty(grabObjectName))
        {
            var g = FindIncludingInactive(grabObjectName);
            if (g != null)
            {
                g.SetActive(true);
                grabObject = g.transform;
                grabStartPos = grabObject.position;
                grabStartRot = grabObject.rotation;

                // het zichtbare midden ligt vaak ver van het draaipunt; onthoud die
                // afwijking zodat we het voorwerp op zijn zichtbare plek kunnen zetten
                var rends = g.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    var b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    grabMeshOffsetLocal = Quaternion.Inverse(grabStartRot) * (b.center - grabStartPos);
                }
                foreach (var rb in g.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;
            }
            else Debug.LogWarning("[TutorialCapture] Voorwerp niet gevonden: " + grabObjectName);
        }
        if (!string.IsNullOrEmpty(placeTargetName))
        {
            var p = FindIncludingInactive(placeTargetName);
            if (p != null)
            {
                p.SetActive(true);
                placeTarget = p.transform;
                placeStartPos = placeTarget.position;
                placeRenderer = p.GetComponentInChildren<Renderer>(true);
                placeBlock = new MaterialPropertyBlock();
                if (placeRenderer != null && placeRenderer.sharedMaterial != null
                    && placeRenderer.sharedMaterial.HasProperty("_BaseColor"))
                    placeOriginalColor = placeRenderer.sharedMaterial.GetColor("_BaseColor");
            }
            else Debug.LogWarning("[TutorialCapture] Doel niet gevonden: " + placeTargetName);
        }

        BuildRay();

        // bij een camerarit zie je geen controllers, enkel de ruimte
        if (shot == "flyover")
        {
            rc.gameObject.SetActive(false);
            lc.gameObject.SetActive(false);
        }

        // opnamecamera
        // Geen MSAA: het oplossen van een multisample-doel plus een terugleesactie
        // per beeld is precies wat de D3D12-renderer onderuit haalde.
        rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
        tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var camGO = new GameObject("CaptureCam");
        vcam = camGO.AddComponent<Camera>();
        vcam.CopyFrom(Camera.main);
        vcam.targetTexture = rt;
        vcam.nearClipPlane = 0.02f;
        vcam.aspect = 16f / 9f;
        vcam.fieldOfView = fieldOfView;
        vcam.allowMSAA = false;
        // De camera rendert gewoon mee in de normale frame. We roepen Render() dus
        // NIET zelf aan; het beeld wordt pas na afloop van de frame teruggelezen.
        vcam.enabled = true;
        Directory.CreateDirectory(outDir);

        UnityEngine.Rendering.RenderPipelineManager.endContextRendering += OnEndFrame;

        if (testTimes != null && testTimes.Length > 0)
        {
            for (int i = 0; i < testTimes.Length; i++)
            {
                for (int k = 0; k < 3; k++) { Apply(testTimes[i]); yield return null; }
                yield return SaveAtEndOfFrame("test_" + i);
            }
            Status = "test klaar";
            Done = true;
            yield break;
        }

        int frames = Mathf.RoundToInt(duration * fps);
        for (int i = 0; i < frames; i++)
        {
            Status = "beeld " + i + "/" + frames;
            Apply(i / (float)fps);
            yield return null;
            yield return SaveAtEndOfFrame("f_" + i.ToString("D5"));
        }
        Status = "klaar";
        Done = true;
    }

    /// <summary>Vervangt het zichtbare controllermodel door een ander model.</summary>
    void SwapModel(Transform controller, string visualName, string assetPath)
    {
        var oldVisual = controller.Find(visualName);
        if (oldVisual != null) oldVisual.gameObject.SetActive(false);

        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
#endif
        if (prefab == null)
        {
            Debug.LogError("[TutorialCapture] Model niet gevonden: " + assetPath);
            return;
        }
        var inst = Instantiate(prefab, controller);
        inst.name = "CaptureControllerModel";
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localEulerAngles = modelEuler;
        inst.transform.localScale = Vector3.one * modelScale;

#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(bodyMaterialPath))
        {
            var bodyMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(bodyMaterialPath);
            if (bodyMat != null)
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                    if (!r.name.ToLower().Contains("power")) r.sharedMaterial = bodyMat;
        }
#endif
    }

    /// <summary>
    /// Maakt een kopie van enkel de trekker uit de skinned mesh van de controller.
    /// De vertices die aan het trekkerbot hangen worden eruit gefilterd, de kopie
    /// gebruikt dezelfde botten en vervormt dus exact mee met het origineel.
    /// </summary>
    void BuildTriggerHighlight()
    {
        // in het vervangen model zoeken, niet in het originele (uitgeschakelde) model
        Transform host = subject != null ? subject : rc;
        Transform searchRoot = host;
        var swapped = host.Find("CaptureControllerModel");
        if (swapped != null) searchRoot = swapped;

        SkinnedMeshRenderer smr = null;
        foreach (var r in searchRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.sharedMesh != null && r.bones != null && r.bones.Length > 0) { smr = r; break; }

        if (smr == null || smr.sharedMesh == null)
        {
            Debug.LogWarning("[TutorialCapture] Geen skinned mesh gevonden voor de knopmarkering.");
            return;
        }

        string wanted = string.IsNullOrEmpty(highlightBoneName) ? triggerBoneName : highlightBoneName;
        int boneIndex = -1;
        for (int i = 0; i < smr.bones.Length; i++)
            if (smr.bones[i] != null && smr.bones[i].name == wanted) { boneIndex = i; break; }
        if (boneIndex < 0)
        {
            Debug.LogWarning("[TutorialCapture] Bot '" + wanted + "' zit niet in de skinned mesh.");
            return;
        }

        var src = smr.sharedMesh;
        var weights = src.boneWeights;
        var verts = src.vertices;
        var normals = src.normals;
        Debug.Log("[TutorialCapture] mesh '" + src.name + "' op " + smr.name
            + " | botindex " + boneIndex + " | vertices " + verts.Length
            + " | gewichten " + weights.Length + " | driehoeken " + (src.triangles.Length / 3));

        // welke vertices horen hoofdzakelijk bij de trekker?
        var onTrigger = new bool[verts.Length];
        for (int i = 0; i < verts.Length && i < weights.Length; i++)
        {
            var w = weights[i];
            float t = 0f;
            if (w.boneIndex0 == boneIndex) t += w.weight0;
            if (w.boneIndex1 == boneIndex) t += w.weight1;
            if (w.boneIndex2 == boneIndex) t += w.weight2;
            if (w.boneIndex3 == boneIndex) t += w.weight3;
            onTrigger[i] = t > 0.5f;
        }

        var tris = new System.Collections.Generic.List<int>();
        foreach (var sub in new[] { 0 })
        {
            var all = src.triangles;
            for (int i = 0; i + 2 < all.Length; i += 3)
                if (onTrigger[all[i]] && onTrigger[all[i + 1]] && onTrigger[all[i + 2]])
                { tris.Add(all[i]); tris.Add(all[i + 1]); tris.Add(all[i + 2]); }
        }

        if (tris.Count == 0)
        {
            Debug.LogWarning("[TutorialCapture] Geen driehoeken gevonden die bij de trekker horen.");
            return;
        }

        // de kopie heel licht opblazen zodat ze niet vecht met het origineel
        var pushed = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++)
            pushed[i] = verts[i] + (normals != null && normals.Length == verts.Length ? normals[i] * 0.0006f : Vector3.zero);

        var copy = new Mesh();
        copy.name = "TriggerHighlightMesh";
        copy.indexFormat = src.indexFormat;
        copy.vertices = pushed;
        if (normals != null && normals.Length == verts.Length) copy.normals = normals;
        copy.boneWeights = weights;
        copy.bindposes = src.bindposes;
        copy.SetTriangles(tris, 0);
        copy.RecalculateBounds();

        var go = new GameObject("CaptureTriggerGlow");
        go.transform.SetParent(smr.transform.parent, false);
        var dup = go.AddComponent<SkinnedMeshRenderer>();
        dup.sharedMesh = copy;
        dup.bones = smr.bones;
        dup.rootBone = smr.rootBone;
        dup.updateWhenOffscreen = true;
        dup.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        glowMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        glowMat.color = highlightColor;
        glowMat.renderQueue = 3100;
        dup.sharedMaterial = glowMat;

        glowRenderer = dup;
        glowRenderer.enabled = false;
        Debug.Log("[TutorialCapture] Trekkermarkering gemaakt uit " + (tris.Count / 3) + " driehoeken.");
    }

    /// <summary>
    /// Zoekt een object op naam, ook als het uitgeschakeld is. Namen komen in deze
    /// scene meermaals voor (toetsen, klemmen), dus een zichtbaar object krijgt
    /// voorrang op een verborgen naamgenoot elders.
    /// </summary>
    static GameObject FindIncludingInactive(string name)
    {
        GameObject inactiveMatch = null;
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name != name) continue;
            if (t.gameObject.activeInHierarchy) return t.gameObject;
            if (inactiveMatch == null) inactiveMatch = t.gameObject;
        }
        return inactiveMatch;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    void BuildRay()
    {
        var go = new GameObject("CaptureRay");
        ray = go.AddComponent<LineRenderer>();
        ray.material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        ray.material.color = Color.white;
        ray.widthMultiplier = 0.006f;
        ray.positionCount = 2;
        ray.numCapVertices = 4;
        ray.enabled = false;

        // de trekker zelf laten oplichten: de vertices die aan het trekkerbot hangen
        // worden als aparte mesh gedupliceerd en met een oplichtend materiaal
        // bovenop de controller gerenderd
        BuildTriggerHighlight();

        // invullicht dat met de camera meeloopt, zodat de controller in de close-up
        // goed leesbaar blijft ook als hij van de plafondlampen afgekeerd staat
        var fgo = new GameObject("CaptureFillLight");
        fillLight = fgo.AddComponent<Light>();
        fillLight.type = LightType.Point;
        fillLight.range = 1.4f;
        fillLight.intensity = 0f;
        fillLight.color = new Color(1f, 0.98f, 0.95f);
        fillLight.shadows = LightShadows.None;

        var lgo = new GameObject("CaptureGlowLight");
        glowLight = lgo.AddComponent<Light>();
        glowLight.type = LightType.Point;
        glowLight.color = highlightColor;
        glowLight.range = glowLightRange;
        glowLight.shadows = LightShadows.None;
        glowLight.enabled = false;

        var r = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        r.name = "CaptureReticle";
        Destroy(r.GetComponent<Collider>());
        r.transform.localScale = new Vector3(0.035f, 0.002f, 0.035f);
        var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        mat.color = new Color(1f, 1f, 1f, 0.9f);
        r.GetComponent<Renderer>().sharedMaterial = mat;
        reticle = r.transform;
        reticle.gameObject.SetActive(false);
    }

    void Apply(float t)
    {
        Vector3 R = camRot * Vector3.right;
        Vector3 F = camRot * Vector3.forward;

        switch (shot)
        {
            case "move": ApplyMove(t, R, F); break;
            case "teleport": ApplyTeleport(t, R, F); break;
            case "grab": ApplyGrab(t, R, F, false); break;
            case "screw": ApplyGrab(t, R, F, true); break;
            case "twist": ApplyTwist(t, R, F); break;
            case "grab2": ApplyGrabTwoHands(t, R, F); break;
            case "place": ApplyPlace(t, R, F); break;
            case "flyover": ApplyFlyover(t); break;
            case "keys": ApplyKeys(t, R, F); break;
            default: ApplyButton(t, R, F); break;
        }
    }

    /// <summary>Camera vliegt vloeiend (Catmull-Rom) langs flyPath en kijkt naar flyLook.</summary>
    void ApplyFlyover(float t)
    {
        if (flyPath == null || flyPath.Length < 2) return;
        float u = Ease(Mathf.Clamp01(t / Mathf.Max(0.01f, duration)));
        Vector3 pos = Spline(flyPath, u);
        Vector3 look = (flyLook != null && flyLook.Length == flyPath.Length) ? Spline(flyLook, u) : pos + Vector3.forward;
        vcam.transform.position = pos;
        vcam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
        vcam.fieldOfView = fieldOfView;
        if (fillLight != null) fillLight.intensity = 0f;
    }

    static Vector3 Spline(Vector3[] pts, float u)
    {
        float f = u * (pts.Length - 1);
        int i = Mathf.Min(Mathf.FloorToInt(f), pts.Length - 2);
        float k = f - i;
        Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Length - 1)];
        return 0.5f * ((2f * p1) + (-p0 + p2) * k + (2f * p0 - 5f * p1 + 4f * p2 - p3) * k * k + (-p0 + 3f * p1 - 3f * p2 + p3) * k * k * k);
    }

    /// <summary>
    /// Controller komt omhoog en richt op de knop. Daarna komt de camera dichtbij en
    /// draait rond de controller, terwijl een ring aanduidt welke knop ingedrukt wordt.
    /// </summary>
    void ApplyButton(float t, Vector3 R, Vector3 F)
    {
        Vector3 aimPos = camPos + R * 0.17f + Vector3.down * 0.18f + F * 0.42f;
        Quaternion aimRot = Quaternion.LookRotation((target - aimPos).normalized, Vector3.up);
        Vector3 restPos = camPos + R * 0.30f + Vector3.down * 0.55f + F * 0.26f;
        Quaternion restRot = aimRot * Quaternion.Euler(-50f, 25f, 0f);

        float k = Ease(t / 1.3f);
        Vector3 tremor = t > 1.3f
            ? new Vector3(Mathf.Sin(t * 7f), Mathf.Sin(t * 5.3f + 1f), 0f) * 0.0015f
            : Vector3.zero;
        rc.position = Vector3.Lerp(restPos, aimPos, k) + tremor;
        rc.rotation = Quaternion.Slerp(restRot, aimRot, k);

        Vector3 lAim = camPos + R * -0.21f + Vector3.down * 0.24f + F * 0.38f;
        lc.position = lAim + Vector3.down * 0.25f * (1f - k);
        lc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(-50f, 0f, 0f);

        // straal verschijnt zodra de controller omhoog is
        float rayOn = Ease((t - 0.9f) / 0.4f);
        ShowRay(rayOn > 0.5f, rc.position, target);

        // de camera komt dichtbij tussen closeUpStart en closeUpEnd
        float z = closeUp ? Ease((t - closeUpStart) / 0.7f) * (1f - Ease((t - closeUpEnd) / 0.7f)) : 0f;

        // tijdens die close-up wordt de trekker een paar keer ingedrukt
        float press = 0f;
        float inStart = closeUpStart + 0.8f;
        float inEnd = closeUpEnd - 0.4f;
        if (pressCount > 0 && t > inStart && t < inEnd)
        {
            float span = (inEnd - inStart) / pressCount;
            float local = Mathf.Repeat(t - inStart, span) / span;
            press = Ease(local / 0.25f) * (1f - Ease((local - 0.45f) / 0.25f));
        }
        PressTrigger(press);

        UpdateHighlight(z, press);
        PlaceCamera(z, t);
    }

    int keysFired = -1;
    Vector3 keyAim;
    bool keyAimSet;

    static GameObject FindActiveByName(string name)
    {
        // eerst een aanklikbaar object (toets, knop, invoerveld) met die naam, anders eender welk
        foreach (var sel in UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Selectable>(FindObjectsSortMode.None))
            if (sel.name == name && sel.gameObject.activeInHierarchy) return sel.gameObject;
        foreach (var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == name && t.gameObject.activeInHierarchy) return t.gameObject;
        return null;
    }

    /// <summary>
    /// Toetsenreeks: de rechtercontroller wijst na elkaar elk object uit keySequence aan
    /// en drukt het echt in (invoerveld krijgt focus, toets/knop krijgt een klik).
    /// </summary>
    void ApplyKeys(float t, Vector3 R, Vector3 F)
    {
        Vector3 aimPos = camPos + R * 0.20f + Vector3.down * 0.22f + F * 0.30f;
        Vector3 restPos = camPos + R * 0.30f + Vector3.down * 0.55f + F * 0.26f;

        int n = keySequence != null ? keySequence.Length : 0;
        int idx = Mathf.Clamp(Mathf.FloorToInt((t - keyStart) / keyInterval), 0, Mathf.Max(0, n - 1));
        float local = n > 0 ? Mathf.Clamp01((t - keyStart - idx * keyInterval) / keyInterval) : 0f;

        Vector3 want = target;
        if (n > 0)
        {
            var go = FindActiveByName(keySequence[idx]);
            if (go != null) want = go.transform.position;
        }
        if (!keyAimSet) { keyAim = want; keyAimSet = true; }
        keyAim = Vector3.Lerp(keyAim, want, 1f - Mathf.Exp(-Time.deltaTime * 9f));

        float k = Ease(t / 1.3f);
        Quaternion aimRot = Quaternion.LookRotation((keyAim - aimPos).normalized, Vector3.up);
        Quaternion restRot = aimRot * Quaternion.Euler(-50f, 25f, 0f);
        rc.position = Vector3.Lerp(restPos, aimPos, k);
        rc.rotation = Quaternion.Slerp(restRot, aimRot, k);

        Vector3 lAim = camPos + R * -0.21f + Vector3.down * 0.30f + F * 0.30f;
        lc.position = lAim + Vector3.down * 0.25f * (1f - k);
        lc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(-50f, 0f, 0f);

        ShowRay(Ease((t - 0.9f) / 0.4f) > 0.5f, rc.position, keyAim);

        // trekker in het midden van elk venster; op de piek wordt het object echt ingedrukt
        float press = 0f;
        if (n > 0 && t >= keyStart && t < keyStart + n * keyInterval)
            press = Ease((local - 0.45f) / 0.12f) * (1f - Ease((local - 0.70f) / 0.12f));
        PressTrigger(press);

        if (n > 0 && t >= keyStart && local >= 0.58f && keysFired < idx)
        {
            keysFired = idx;
            var go = FindActiveByName(keySequence[idx]);
            if (go != null)
            {
                var input = go.GetComponent<TMPro.TMP_InputField>();
                if (input != null) { input.Select(); input.ActivateInputField(); }
                else
                {
                    var es = UnityEngine.EventSystems.EventSystem.current;
                    var ev = new UnityEngine.EventSystems.PointerEventData(es) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
                    UnityEngine.EventSystems.ExecuteEvents.Execute(go, ev, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
                    UnityEngine.EventSystems.ExecuteEvents.Execute(go, ev, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
                    UnityEngine.EventSystems.ExecuteEvents.Execute(go, ev, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                }
            }
        }

        if (!string.IsNullOrEmpty(keyboardObjectName))
        {
            var kb = FindActiveByName(keyboardObjectName);
            if (kb != null) { kb.transform.position = keyboardPos; kb.transform.rotation = Quaternion.Euler(keyboardEuler); }
        }

        UpdateHighlight(0f, press);
        PlaceCamera(0f, t);
    }

    /// <summary>
    /// Bewegen: eerst een close-up rond de joystick die kantelt, daarna een wijd beeld
    /// waarin de speler vooruit schuift en opzij stapt.
    /// </summary>
    void ApplyMove(float t, Vector3 R, Vector3 F)
    {
        Quaternion hold = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(-42f, 0f, 0f);
        Vector3 baseL = camPos + R * -0.20f + Vector3.down * 0.25f + F * 0.34f;
        Vector3 baseR = camPos + R * 0.20f + Vector3.down * 0.25f + F * 0.34f;

        ShowRay(false, Vector3.zero, Vector3.zero);

        // joystick vooruit tijdens de close-up, daarna opzij tijdens het wijde beeld
        float fwd = Mathf.Clamp01(Ease((t - closeUpStart - 0.5f) / 0.5f) - Ease((t - closeUpEnd + 1.2f) / 0.5f));
        float side = Mathf.Clamp01(Ease((t - closeUpEnd - 0.9f) / 0.4f) - Ease((t - closeUpEnd - 2.3f) / 0.4f));
        PressTrigger(fwd);
        if (rStick != null && rStick != rTrigger)
            rStick.localEulerAngles = rStickOrig + new Vector3(-20f * fwd, 0f, 20f * side);

        // verplaatsing van de speler, pas nadat de close-up voorbij is
        float dz = Mathf.Clamp(t - closeUpEnd, 0f, 1.6f) * 0.6f;
        float dx = Mathf.Clamp(t - closeUpEnd - 1.0f, 0f, 1.3f) * 0.45f;
        Vector3 shift = F * dz + R * dx;

        lc.position = baseL + shift;
        rc.position = baseR + shift;
        lc.rotation = hold;
        rc.rotation = hold;

        float z = closeUp ? Ease((t - closeUpStart) / 0.7f) * (1f - Ease((t - closeUpEnd) / 0.7f)) : 0f;
        UpdateHighlight(z, fwd);

        if (z <= 0.001f)
        {
            if (fillLight != null) fillLight.intensity = 0f;
            vcam.transform.position = camPos + shift;
            vcam.transform.rotation = camRot;
            vcam.fieldOfView = fieldOfView;
        }
        else PlaceCamera(z, t);
    }

    /// <summary>
    /// Teleporteren: joystick vooruit, de gebogen straal verschijnt en wijst naar de
    /// teleportplek, en bij het loslaten staat de speler er.
    /// </summary>
    void ApplyTeleport(float t, Vector3 R, Vector3 F)
    {
        float jumpAt = duration - 2.2f;

        Vector3 holdL = camPos + R * -0.19f + Vector3.down * 0.22f + F * 0.36f;
        Vector3 holdR = camPos + R * 0.21f + Vector3.down * 0.28f + F * 0.30f;

        // joystick vooruit geduwd tot het moment van teleporteren
        float push = Mathf.Clamp01(Ease((t - 1.0f) / 0.4f) - Ease((t - jumpAt) / 0.25f));
        PressTrigger(push);
        if (rStick != null && rStick != rTrigger)
            rStick.localEulerAngles = rStickOrig + new Vector3(-20f * push, 0f, 0f);

        // na het loslaten staat de speler op de teleportplek
        float jump = Ease((t - jumpAt) / 0.2f);
        Vector3 dest = new Vector3(target.x, camPos.y, target.z);
        Vector3 eye = Vector3.Lerp(camPos, dest, jump);
        Vector3 shift = eye - camPos;

        // de controller die teleporteert richt op het doel, de andere hangt rustig
        Transform aim = teleportRight ? rc : lc, rest = teleportRight ? lc : rc;
        Vector3 aimHold = (teleportRight ? holdR : holdL) + shift, restHold = (teleportRight ? holdL : holdR) + shift;
        aim.position = aimHold;
        rest.position = restHold;
        aim.rotation = Quaternion.LookRotation((target - aimHold).normalized, Vector3.up);
        rest.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(-45f, 0f, 0f);

        ShowRay(push > 0.25f && jump < 0.5f, aim.position, target, true);

        float z = closeUp ? Ease((t - closeUpStart) / 0.6f) * (1f - Ease((t - closeUpEnd) / 0.6f)) : 0f;
        UpdateHighlight(z, push);

        if (z <= 0.001f)
        {
            if (fillLight != null) fillLight.intensity = 0f;
            vcam.transform.position = eye;
            vcam.transform.rotation = camRot;
            vcam.fieldOfView = fieldOfView;
        }
        else PlaceCamera(z, t);
    }

    /// <summary>
    /// Vastnemen: de hand gaat naar het voorwerp, de grijpknop licht op en sluit, het
    /// voorwerp komt mee. Met screwMode draait de pols daarna rond alsof je schroeft,
    /// en komt de schroef stukje bij beetje los.
    /// </summary>
    /// <summary>
    /// De schroevendraaier staat al op de schroef: de hand neemt de handgreep vast en draait
    /// de pols tegen de klok in. Schroevendraaier en schroef komen daarbij langzaam omhoog.
    /// </summary>
    void ApplyTwist(float t, Vector3 R, Vector3 F)
    {
        if (grabObject == null) return;

        float reachEnd = 1.8f, gripAt = 2.1f, spinStart = 2.6f;
        float spinSpan = Mathf.Max(0.1f, duration - 0.8f - spinStart);
        float u = Mathf.Clamp01((t - spinStart) / spinSpan);
        float angle = -u * screwTurns * 360f;                   // tegen de klok in, van boven gezien
        Vector3 rise = screwOutDirection * u;

        // handgreep = bovenste deel van de schroevendraaier
        var rends = grabObject.GetComponentsInChildren<Renderer>(true);
        Bounds b = rends.Length > 0 ? rends[0].bounds : new Bounds(grabStartPos, Vector3.one * 0.1f);
        if (t <= 0.05f) { foreach (var r in rends) b.Encapsulate(r.bounds); twistGrip = new Vector3(b.center.x, b.max.y - b.size.y * 0.18f, b.center.z) - grabStartPos; }
        Vector3 axisPoint = grabStartPos + new Vector3(twistGrip.x, 0f, twistGrip.z);
        Vector3 grip = grabStartPos + twistGrip + rise;

        Quaternion spin = Quaternion.AngleAxis(angle, Vector3.up);
        Vector3 flatF = F; flatF.y = 0f; flatF.Normalize();
        Quaternion baseRot = Quaternion.LookRotation((flatF * 0.55f + Vector3.down * 0.85f).normalized, flatF);
        Vector3 handAtGrip = grip + spin * (-flatF * 0.045f + Vector3.up * 0.035f);

        Vector3 rest = camPos + R * 0.26f + Vector3.down * 0.62f + F * 0.26f;
        Vector3 handPos = Vector3.Lerp(rest, handAtGrip, Ease(t / reachEnd));
        Quaternion handRot = Quaternion.Slerp(Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(20f, 0f, 0f), spin * baseRot, Ease(t / reachEnd));

        PressTrigger(Ease((t - gripAt) / 0.4f));

        rc.position = handPos;
        rc.rotation = handRot;
        lc.position = camPos + R * -0.24f + Vector3.down * 0.45f + F * 0.22f;
        lc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(-40f, 0f, 0f);

        // schroevendraaier draait rond zijn eigen as en komt met de schroef mee omhoog
        grabObject.rotation = spin * grabStartRot;
        grabObject.position = axisPoint + spin * (grabStartPos - axisPoint) + rise;
        if (placeTarget != null)
        {
            placeTarget.position = placeStartPos + rise;
        }
        ShowRay(false, Vector3.zero, Vector3.zero);
        PlaceCamera(0f, t);
    }

    Vector3 twistGrip;

    /// <summary>
    /// Een zwaar voorwerp met twee handen: beide controllers komen links en rechts tegen het
    /// voorwerp, knijpen tegelijk de grijpknop in, tillen het op en zetten het op placeTarget.
    /// </summary>
    void ApplyGrabTwoHands(float t, Vector3 R, Vector3 F)
    {
        if (grabObject == null) return;
        float reachEnd = 2.0f, gripAt = 2.3f, carryStart = 2.9f, carryEnd = duration - 1.6f;

        var rends = grabObject.GetComponentsInChildren<Renderer>(true);
        Bounds b = rends.Length > 0 ? rends[0].bounds : new Bounds(grabStartPos, Vector3.one * 0.2f);
        foreach (var r in rends) b.Encapsulate(r.bounds);
        Vector3 centerOffset = b.center - grabObject.position;
        float halfW = Mathf.Max(b.extents.x, b.extents.z) * 0.85f;

        Vector3 flatR = R; flatR.y = 0f; flatR.Normalize();
        Vector3 start = grabStartPos;
        Vector3 end = placeTarget != null ? placeTarget.position + Vector3.up * 0.03f : start + F * 0.3f;

        float carry = Ease((t - carryStart) / Mathf.Max(0.1f, carryEnd - carryStart));
        Vector3 objPos = Vector3.Lerp(start, end, carry) + Vector3.up * (0.22f * Mathf.Sin(carry * Mathf.PI));
        if (t >= carryStart) { grabObject.position = objPos; grabObject.rotation = grabStartRot; }
        else { grabObject.position = start; grabObject.rotation = grabStartRot; }

        Vector3 c = grabObject.position + centerOffset;
        Vector3 rAt = c + flatR * (halfW + 0.03f) - F * 0.02f;
        Vector3 lAt = c - flatR * (halfW + 0.03f) - F * 0.02f;
        Vector3 rRest = camPos + R * 0.26f + Vector3.down * 0.62f + F * 0.26f;
        Vector3 lRest = camPos - R * 0.26f + Vector3.down * 0.62f + F * 0.26f;
        float reach = Ease(t / reachEnd);
        // na het neerzetten laten beide handen los en gaan iets terug
        float release = Ease((t - carryEnd - 0.4f) / 0.6f);
        rc.position = Vector3.Lerp(Vector3.Lerp(rRest, rAt, reach), rAt + flatR * 0.08f + Vector3.up * 0.05f, release);
        lc.position = Vector3.Lerp(Vector3.Lerp(lRest, lAt, reach), lAt - flatR * 0.08f + Vector3.up * 0.05f, release);
        rc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(20f, 0f, 70f);
        lc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(20f, 0f, -70f);

        float grip = Ease((t - gripAt) / 0.4f) * (1f - release);
        PressTrigger(grip);

        ShowRay(false, Vector3.zero, Vector3.zero);
        PlaceCamera(0f, t);
    }

    void ApplyGrab(float t, Vector3 R, Vector3 F, bool screwMode)
    {
        if (grabObject == null) return;

        float reachEnd = 2.0f;
        float gripAt = 2.3f;

        // de hand komt van onder in beeld naar het voorwerp toe
        Vector3 rest = camPos + R * 0.26f + Vector3.down * 0.62f + F * 0.26f;
        Vector3 atObject = grabStartPos - F * 0.03f + Vector3.down * 0.01f;
        float reach = Ease(t / reachEnd);
        Vector3 handPos = Vector3.Lerp(rest, atObject, reach);

        Quaternion handRot = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(20f, 0f, 0f);

        // grijpknop dichtknijpen
        float grip = Ease((t - gripAt) / 0.4f);
        PressTrigger(grip);

        // na het grijpen draagt de hand het voorwerp naar zijn werkplek
        Vector3 carryTo = grabMoveTo == Vector3.zero ? atObject + Vector3.up * 0.18f : grabMoveTo;
        float carry = Ease((t - gripAt - 0.5f) / 1.4f);
        handPos = Vector3.Lerp(handPos, carryTo, carry);

        float wrist = 0f;
        if (screwMode)
        {
            // pols ronddraaien zodra het gereedschap op zijn plek zit
            float spinStart = gripAt + 1.9f;
            float spinSpan = Mathf.Max(0.1f, duration - 1.2f - spinStart);
            float u = Mathf.Clamp01((t - spinStart) / spinSpan);
            wrist = u * screwTurns * 360f;

            // de schroef komt ondertussen naar buiten
            if (placeTarget != null)
                placeTarget.position = placeStartPos + screwOutDirection * u;
        }

        rc.position = handPos;
        rc.rotation = handRot * Quaternion.Euler(0f, 0f, wrist);
        lc.position = camPos + R * -0.24f + Vector3.down * 0.45f + F * 0.22f;
        lc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(-40f, 0f, 0f);

        // het voorwerp volgt de hand zodra het vastgenomen is
        if (grip > 0.5f)
        {
            Quaternion rot = rc.rotation * Quaternion.Euler(grabHoldEuler);
            Vector3 wantedCenter = rc.position + rc.right * grabHoldOffset.x
                + rc.up * grabHoldOffset.y + rc.forward * grabHoldOffset.z;
            grabObject.rotation = rot;
            grabObject.position = wantedCenter - rot * grabMeshOffsetLocal;
        }
        else
        {
            grabObject.position = grabStartPos;
            grabObject.rotation = grabStartRot;
        }

        ShowRay(false, Vector3.zero, Vector3.zero);

        float z = closeUp ? Ease((t - closeUpStart) / 0.7f) * (1f - Ease((t - closeUpEnd) / 0.7f)) : 0f;
        UpdateHighlight(z, grip);
        PlaceCamera(z, t);
    }

    /// <summary>
    /// Plaatsen: het voorwerp wordt naar de klem gebracht, en die kleurt groen
    /// zodra het er juist in zit.
    /// </summary>
    void ApplyPlace(float t, Vector3 R, Vector3 F)
    {
        if (grabObject == null) return;

        float arriveAt = duration * 0.55f;
        float u = Ease(t / arriveAt);

        Vector3 from = grabStartPos;
        Vector3 to = placeTarget != null ? placeTarget.position : grabStartPos + F * 0.1f;

        // het voorwerp zweeft in de hand naar de klem toe, met een boogje
        Vector3 pos = Vector3.Lerp(from, to, u) + Vector3.up * 0.06f * Mathf.Sin(u * Mathf.PI);
        grabObject.position = pos;
        grabObject.rotation = grabStartRot;

        rc.position = pos - F * 0.10f + Vector3.down * 0.07f;
        rc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(20f, 0f, 0f);
        lc.position = camPos + R * -0.24f + Vector3.down * 0.45f + F * 0.22f;
        lc.rotation = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Euler(-40f, 0f, 0f);

        PressTrigger(Mathf.Clamp01(1f - Ease((t - arriveAt - 0.4f) / 0.4f)));

        // de klem kleurt groen zodra het stuk erin zit
        if (placeRenderer != null)
        {
            float ok = Ease((t - arriveAt) / 0.3f);
            placeBlock.SetColor("_BaseColor", Color.Lerp(placeOriginalColor, placeOkColor, ok));
            placeBlock.SetColor("_EmissionColor", placeOkColor * (1.4f * ok));
            placeRenderer.SetPropertyBlock(placeBlock);
        }

        ShowRay(false, Vector3.zero, Vector3.zero);

        float z = closeUp ? Ease((t - closeUpStart) / 0.7f) * (1f - Ease((t - closeUpEnd) / 0.7f)) : 0f;
        UpdateHighlight(z, 0f);
        PlaceCamera(z, t);
    }

    void ShowRay(bool on, Vector3 from, Vector3 to, bool curved = false)
    {
        if (ray == null) return;
        ray.enabled = on;
        if (reticle != null) reticle.gameObject.SetActive(on && showReticle);
        if (!on) return;

        if (!curved)
        {
            ray.positionCount = 2;
            ray.SetPosition(0, from);
            ray.SetPosition(1, to);
        }
        else
        {
            const int n = 24;
            ray.positionCount = n;
            Vector3 mid = (from + to) * 0.5f + Vector3.up * 0.9f;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                Vector3 a = Vector3.Lerp(from, mid, u);
                Vector3 b = Vector3.Lerp(mid, to, u);
                ray.SetPosition(i, Vector3.Lerp(a, b, u));
            }
        }
        if (reticle != null && showReticle) reticle.position = to + Vector3.up * 0.005f;
    }

    /// <summary>Beweegt de gemarkeerde knop: trekker indrukken, joystick kantelen, grip knijpen.</summary>
    void PressTrigger(float amount)
    {
        if (rTrigger == null) return;
        rTrigger.localEulerAngles = rTriggerOrig + pressAxis.normalized * (pressDegrees * amount);
    }

    /// <summary>
    /// De camera komt naar de controller toe en draait er in een boog omheen, zodat de
    /// leerling de knop vanuit meerdere hoeken ziet. Bij zoom 0 staat ze op ooghoogte.
    /// </summary>
    void PlaceCamera(float zoom, float t)
    {
        if (fillLight != null) fillLight.intensity = 2.6f * zoom;

        if (zoom <= 0.001f)
        {
            vcam.transform.position = camPos;
            vcam.transform.rotation = camRot;
            vcam.fieldOfView = fieldOfView;
            return;
        }

        Vector3 focus = rTrigger != null ? rTrigger.position : (subject != null ? subject.position : rc.position);

        // hoek loopt door over de hele close-up, zodat de camera rond de knop draait
        float span = Mathf.Max(0.01f, closeUpEnd - closeUpStart);
        float u = Mathf.Clamp01((t - closeUpStart) / span);
        float angle = -orbitDegrees * 0.5f + orbitDegrees * Ease(u);

        // startpunt van de boog: schuin voor de controller, vanaf de kant van de speler
        Vector3 fromPlayer = (focus - camPos);
        fromPlayer.y = 0f;
        if (fromPlayer.sqrMagnitude < 0.0001f) fromPlayer = Vector3.forward;
        fromPlayer.Normalize();

        Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * (-fromPlayer);
        Vector3 orbitPos = focus + dir * orbitRadius + Vector3.up * orbitHeight;

        Vector3 cPos = Vector3.Lerp(camPos, orbitPos, zoom);
        Quaternion look = Quaternion.LookRotation((focus - cPos).normalized, Vector3.up);
        vcam.transform.position = cPos;
        vcam.transform.rotation = Quaternion.Slerp(camRot, look, zoom);
        vcam.fieldOfView = Mathf.Lerp(fieldOfView, 38f, zoom);

        // het invullicht hangt net naast de camera
        if (fillLight != null)
            fillLight.transform.position = cPos + vcam.transform.up * 0.15f - vcam.transform.right * 0.1f;
    }

    /// <summary>
    /// Laat de knop zelf oplichten: het gloeivlak pulseert rustig en wordt feller
    /// op het moment dat de knop ingedrukt wordt.
    /// </summary>
    void UpdateHighlight(float zoom, float press)
    {
        if (glowRenderer == null) return;

        // zonder close-up blijft de knop gewoon de hele opname oplichten
        float visible = closeUp ? Mathf.Clamp01(zoom * 2f) : 1f;
        bool on = showHighlight && visible > 0.05f;
        if (glowRenderer.enabled != on) glowRenderer.enabled = on;
        if (glowLight != null) glowLight.enabled = on;
        if (!on) return;

        float pulse = 0.72f + 0.28f * Mathf.Sin(Time.time * 4.5f);
        float strength = Mathf.Clamp01(pulse * (0.65f + 0.75f * press)) * visible;

        // de trekker zelf kleurt op en wordt bijna wit op het moment van indrukken
        glowMat.color = Color.Lerp(highlightColor, Color.white, press * 0.3f) * (0.5f + 0.55f * strength);

        // klein lampje in de trekker, zodat de behuizing eromheen mee oplicht
        if (glowLight != null)
        {
            glowLight.transform.position = rTrigger != null ? rTrigger.position : rc.position;
            glowLight.intensity = glowLightIntensity * strength;
            glowLight.range = glowLightRange;
        }
    }

    /// <summary>
    /// Vraagt om het huidige beeld weg te schrijven en wacht tot dat gebeurd is.
    /// Het terugleren gebeurt pas nadat de frame volledig gerenderd is.
    /// </summary>
    IEnumerator SaveAtEndOfFrame(string name)
    {
        pendingName = name;
        pendingSave = true;

        float deadline = Time.realtimeSinceStartup + 5f;
        while (pendingSave && Time.realtimeSinceStartup < deadline)
            yield return null;

        if (pendingSave)
        {
            pendingSave = false;
            Debug.LogWarning("[TutorialCapture] Geen beeld ontvangen voor " + name
                + ". Staat het Game-venster open?");
        }
    }

    /// <summary>
    /// Wordt aangeroepen als de render pipeline klaar is met de frame. Dit is het
    /// enige veilige moment om de render texture terug te lezen.
    /// </summary>
    void OnEndFrame(UnityEngine.Rendering.ScriptableRenderContext ctx, System.Collections.Generic.List<Camera> cameras)
    {
        if (!pendingSave || requestSent || rt == null) return;

        // Asynchroon terugleren: ReadPixels blokkeert de GPU en liet de
        // driver-timeout afgaan (DXGI_ERROR_DEVICE_REMOVED).
        requestSent = true;
        string name = pendingName;
        UnityEngine.Rendering.AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, req =>
        {
            requestSent = false;
            if (req.hasError)
            {
                Debug.LogWarning("[TutorialCapture] Beeld " + name + " kon niet teruggelezen worden.");
                pendingSave = false;
                return;
            }

            if (tex == null || tex.width != W || tex.height != H)
            {
                if (tex != null) Destroy(tex);
                tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            }
            tex.LoadRawTextureData(req.GetData<byte>());
            tex.Apply(false);
            File.WriteAllBytes(Path.Combine(outDir, name + ".jpg"), tex.EncodeToJPG(jpgQuality));
            pendingSave = false;
        });
    }

    void OnDestroy() { Cleanup(); }
    void OnDisable() { Cleanup(); }

    void Cleanup()
    {
        UnityEngine.Rendering.RenderPipelineManager.endContextRendering -= OnEndFrame;
        UnityEngine.Rendering.AsyncGPUReadback.WaitAllRequests();
        if (rt != null) { rt.Release(); rt = null; }
        if (tex != null) { Destroy(tex); tex = null; }
    }
}
