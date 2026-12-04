using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class LightManager : MonoBehaviour
{
    [System.Serializable]
    private sealed class Lamp
    {
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [Tooltip("Drag the bulb mesh GameObject here. A parent with one child MeshRenderer also works.")]
        public GameObject modelObject;
        [Tooltip("Material element on the renderer. Element 0 is the first slot.")]
        [Min(0)] public int materialSlot;
        [Tooltip("Optional. Defaults to the material already assigned to the selected slot.")]
        public Material onMaterial;
        [Tooltip("Optional for URP/Lit. Leave empty for a copy with emission off, or assign your own off material.")]
        public Material offMaterial;
        [Tooltip("Optional. A separate light GameObject to switch with the material. A single light under Model Object is found automatically.")]
        public GameObject lightObject;

        // Read renderer references saved by the previous version of the component.
        [FormerlySerializedAs("modelRenderer"), SerializeField, HideInInspector]
        private Renderer previousRenderer;

        private Renderer targetRenderer;
        private GameObject switchObject;
        private Material resolvedOnMaterial;
        private Material resolvedOffMaterial;
        private Material generatedOffMaterial;
        private bool materialIsOn = true;
        public bool IsOn => switchObject != null ? switchObject.activeSelf : materialIsOn;

        public void Prepare(LightManager manager)
        {
            // Keep existing assignments, including older entries that only specified a light.
            if (modelObject != null)
                targetRenderer = FindMesh(modelObject, manager);
            else if (previousRenderer != null)
                targetRenderer = previousRenderer;
            switchObject = lightObject;
            if (switchObject == null && modelObject != null)
            {
                Light[] sources = modelObject.GetComponentsInChildren<Light>(true);
                if (sources.Length == 1)
                    switchObject = sources[0].gameObject;
            }
            if (switchObject != null && (manager.transform.IsChildOf(switchObject.transform) ||
                (targetRenderer != null && targetRenderer.transform.IsChildOf(switchObject.transform))))
            {
                Debug.LogWarning("LightManager will keep " + switchObject.name +
                    " active. Assign a separate light child to switch the light GameObject too.", manager);
                switchObject = null;
            }

            if (targetRenderer == null)
                return;

            Material[] materials = targetRenderer.sharedMaterials;
            if (materialSlot < 0 || materialSlot >= materials.Length)
            {
                Debug.LogWarning("LightManager: check the Material Slot on " + targetRenderer.name + ".", manager);
                return;
            }

            Material original = materials[materialSlot];
            if (switchObject == null && offMaterial != null)
                materialIsOn = original != offMaterial;
            resolvedOnMaterial = onMaterial != null ? onMaterial : original;
            resolvedOffMaterial = offMaterial;
            if (resolvedOnMaterial == null || resolvedOnMaterial == offMaterial)
            {
                Debug.LogWarning("LightManager: assign a glowing On Material for " + targetRenderer.name + ".", manager);
                return;
            }
            if (resolvedOffMaterial != null)
                return;

            if (!resolvedOnMaterial.HasProperty(EmissionColor))
            {
                Debug.LogWarning("LightManager: assign an Off Material for this shader on " + targetRenderer.name + ".", manager);
                return;
            }

            generatedOffMaterial = new Material(resolvedOnMaterial);
            generatedOffMaterial.name = resolvedOnMaterial.name + " (Lamp Off)";
            generatedOffMaterial.SetColor(EmissionColor, Color.black);
            generatedOffMaterial.DisableKeyword("_EMISSION");
            resolvedOffMaterial = generatedOffMaterial;
        }

        private static MeshRenderer FindMesh(GameObject model, LightManager manager)
        {
            MeshRenderer mesh = model.GetComponent<MeshRenderer>();
            if (mesh != null)
                return mesh;

            MeshRenderer[] children = model.GetComponentsInChildren<MeshRenderer>(true);
            if (children.Length == 1)
                return children[0];

            Debug.LogWarning("LightManager: found " + children.Length + " child MeshRenderers on " + model.name +
                ". Drag the GameObject with the bulb's MeshRenderer into Model Object.", manager);
            return null;
        }

        public void SetOn(bool turnOn)
        {
            materialIsOn = turnOn;
            Material target = turnOn ? resolvedOnMaterial : resolvedOffMaterial;
            if (targetRenderer != null && target != null)
            {
                Material[] materials = targetRenderer.sharedMaterials;
                if (materialSlot >= 0 && materialSlot < materials.Length && materials[materialSlot] != target)
                {
                    materials[materialSlot] = target;
                    targetRenderer.sharedMaterials = materials;
                }
            }

            if (switchObject != null && switchObject.activeSelf != turnOn)
                switchObject.SetActive(turnOn);
        }

        public void Release()
        {
            if (generatedOffMaterial == null)
                return;

            if (targetRenderer != null)
            {
                Material[] materials = targetRenderer.sharedMaterials;
                if (materialSlot >= 0 && materialSlot < materials.Length && materials[materialSlot] == generatedOffMaterial)
                {
                    materials[materialSlot] = resolvedOnMaterial;
                    targetRenderer.sharedMaterials = materials;
                }
            }
            UnityEngine.Object.Destroy(generatedOffMaterial);
        }
    }

    [SerializeField] private List<Lamp> lamps = new List<Lamp>();
    // Keep the original serialized field so existing scenes and prefab references still load.
    [SerializeField, HideInInspector] private List<Light> lights = new List<Light>();

    [Tooltip("Deactivate the listed light GameObjects and apply their off materials at startup.")]
    [SerializeField] private bool startLightsOff = true;

    [Header("Flicker")]
    [Tooltip("If true, TurnOnLights() flickers the lights before they stay on (use for power coming on).")]
    [SerializeField] private bool flickerOnPowerOn = false;
    [SerializeField, Min(1)] private int flickerCount = 3;
    [Tooltip("Shortest time in seconds for an on or off pulse.")]
    [SerializeField, Min(0.01f)] private float minInterval = 0.15f;
    [Tooltip("Longest time in seconds for an on or off pulse.")]
    [SerializeField, Min(0.01f)] private float maxInterval = 0.35f;
    [Tooltip("Uncheck to return each light to its previous on/off state after the flicker.")]
    [SerializeField] private bool stayOnAfterFlicker = true;

    [Header("Player Buttons")]
    [Tooltip("Display On and Off buttons in the Game view. Disable to use your own UI.")]
    [SerializeField] private bool showGameButtons = true;
    [Tooltip("Optional custom Yes/No panel. The built-in buttons create their own prompt when this is empty.")]
    [SerializeField] private GameObject flickerPrompt;

    public bool FlickerOnPowerOn => flickerOnPowerOn;

    private GameObject controlsCanvas;
    private bool[] statesAfterFlicker;
    private IEnumerator activeFlicker;
    private bool initialized;

    private void UpgradeLightList()
    {
        foreach (Light oldLight in lights)
        {
            if (oldLight == null)
                continue;

            GameObject target = oldLight.gameObject;
            if (!lamps.Exists(lamp => lamp != null && lamp.lightObject == target))
                lamps.Add(new Lamp { lightObject = target });
        }
        lights.Clear();
    }

    private void Awake()
    {
        Initialize();
    }

    private void Start()
    {
        if (showGameButtons)
            CreateGameButtons();
    }

    private void OnEnable()
    {
        if (controlsCanvas != null)
            controlsCanvas.SetActive(true);
    }

    private void Initialize()
    {
        if (initialized)
            return;
        initialized = true;
        if (flickerPrompt != null && transform.IsChildOf(flickerPrompt.transform))
        {
            Debug.LogWarning("LightManager: use a separate UI panel for Flicker Prompt.", this);
            flickerPrompt = null;
        }
        ShowPrompt(false);
        UpgradeLightList();
        // Prepare every material slot before switching off any of the lamps.
        foreach (Lamp lamp in lamps)
        {
            if (lamp != null)
                lamp.Prepare(this);
        }
        foreach (Lamp lamp in lamps)
        {
            if (lamp != null)
                lamp.SetOn(!startLightsOff && lamp.IsOn);
        }
    }

    // Power comes on: flickers first if Flicker On Power On is true, otherwise instant.
    public void TurnOnLights()
    {
        if (flickerOnPowerOn)
        {
            StartFlicker(true);
            return;
        }

        TurnOnLightsInstant();
    }

    private void TurnOnLightsInstant()
    {
        Initialize();
        ShowPrompt(false);
        StopActiveFlicker();
        SetLights(true);
    }

    public void TurnOffLights()
    {
        Initialize();
        ShowPrompt(false);
        StopActiveFlicker();
        SetLights(false);
    }

    // Connect a player-facing On button to this method.
    public void TurnOnAndAskToFlicker()
    {
        if (flickerOnPowerOn)
        {
            TurnOnLights();
            return;
        }

        TurnOnLightsInstant();
        if (flickerPrompt == null)
        {
            if (showGameButtons && controlsCanvas == null)
                CreateGameButtons();
            else
            {
                Debug.LogWarning("LightManager: assign Flicker Prompt or enable Show Game Buttons.", this);
                return;
            }
        }
        ShowPrompt(true);
    }

    private void ShowPrompt(bool show)
    {
        if (flickerPrompt != null && flickerPrompt.activeSelf != show)
            flickerPrompt.SetActive(show);
    }

    public void FlickerLights()
    {
        StartFlicker(false);
    }

    private void StartFlicker(bool forceStayOn)
    {
        Initialize();
        ShowPrompt(false);
        if (!isActiveAndEnabled || activeFlicker != null || lamps.Count == 0)
            return;

        if (statesAfterFlicker == null || statesAfterFlicker.Length != lamps.Count)
            statesAfterFlicker = new bool[lamps.Count];

        for (int i = 0; i < lamps.Count; i++)
        {
            Lamp lamp = lamps[i];
            statesAfterFlicker[i] = forceStayOn || stayOnAfterFlicker || (lamp != null && lamp.IsOn);
        }

        // Set the handle first because activating a target can invoke its OnEnable immediately.
        activeFlicker = PlayFlicker();
        StartCoroutine(activeFlicker);
    }

    private IEnumerator PlayFlicker()
    {
        int pulses = Mathf.Max(1, flickerCount);
        float shortest = Mathf.Max(0.01f, minInterval);
        float longest = Mathf.Max(shortest, maxInterval);

        for (int pulse = 0; pulse < pulses; pulse++)
        {
            SetLights(true);
            yield return new WaitForSeconds(Random.Range(shortest, longest));
            SetLights(false);
            yield return new WaitForSeconds(Random.Range(shortest, longest));
        }

        ApplyFinalStates();
    }

    private void OnDisable()
    {
        ShowPrompt(false);
        if (controlsCanvas != null)
            controlsCanvas.SetActive(false);
        if (activeFlicker == null)
            return;

        StopActiveFlicker();
        ApplyFinalStates();
    }

    private void OnDestroy()
    {
        if (controlsCanvas != null)
            Destroy(controlsCanvas);
        foreach (Lamp lamp in lamps)
        {
            if (lamp != null)
                lamp.Release();
        }
    }

    private void StopActiveFlicker()
    {
        if (activeFlicker == null)
            return;

        StopCoroutine(activeFlicker);
        activeFlicker = null;
    }

    private void ApplyFinalStates()
    {
        int count = Mathf.Min(lamps.Count, statesAfterFlicker.Length);
        for (int i = 0; i < count; i++)
        {
            if (lamps[i] != null)
                lamps[i].SetOn(statesAfterFlicker[i]);
        }
        activeFlicker = null;
    }

    private void SetLights(bool turnOn)
    {
        foreach (Lamp lamp in lamps)
        {
            if (lamp != null)
                lamp.SetOn(turnOn);
        }
    }

    private void CreateGameButtons()
    {
        if (controlsCanvas != null)
            return;
        EnsureEventSystem();
        controlsCanvas = new GameObject("Light Controls", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        Transform controlsRoot = controlsCanvas.transform;
        Canvas canvas = controlsCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = controlsCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        if (transform.GetComponentInParent<Canvas>() == null)
            controlsRoot.SetParent(transform, false);

        AddButton(controlsRoot, "On", 16, 16, TurnOnAndAskToFlicker);
        AddButton(controlsRoot, "Off", 120, 16, TurnOffLights);
        if (flickerPrompt != null)
            return;

        flickerPrompt = new GameObject("Flicker Prompt", typeof(RectTransform), typeof(Image));
        Place(flickerPrompt, controlsRoot, 16, 64, 272, 88);
        flickerPrompt.GetComponent<Image>().color = new Color(0.09f, 0.1f, 0.12f, 0.97f);

        GameObject label = DefaultControls.CreateText(new DefaultControls.Resources());
        Place(label, flickerPrompt.transform, 12, 6, 248, 30);
        Text question = label.GetComponent<Text>();
        question.text = "Flicker after turning on?";
        question.fontSize = 17;
        question.color = Color.white;
        question.alignment = TextAnchor.MiddleLeft;
        question.raycastTarget = false;
        AddButton(flickerPrompt.transform, "Yes", 12, 40, FlickerLights);
        AddButton(flickerPrompt.transform, "No", 116, 40, TurnOnLightsInstant);
        ShowPrompt(false);
    }

    private static void EnsureEventSystem()
    {
        EventSystem events = EventSystem.current;
        if (events == null)
            events = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        if (events.GetComponent<BaseInputModule>() != null)
            return;
#if ENABLE_INPUT_SYSTEM
        events.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        events.gameObject.AddComponent<StandaloneInputModule>();
#endif
    }

    private static void AddButton(Transform parent, string caption, int x, int y, UnityAction onClick)
    {
        GameObject obj = DefaultControls.CreateButton(new DefaultControls.Resources());
        obj.name = caption;
        Place(obj, parent, x, y, 96, 38);
        Text label = obj.GetComponentInChildren<Text>();
        label.text = caption;
        label.fontSize = 17;
        label.color = Color.black;
        Button button = obj.GetComponent<Button>();
        button.targetGraphic = obj.GetComponent<Image>();
        button.onClick.AddListener(onClick);
    }

    private static void Place(GameObject obj, Transform parent, int x, int y, int width, int height)
    {
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        Vector2 topLeft = new Vector2(0f, 1f);
        rect.anchorMin = topLeft;
        rect.anchorMax = topLeft;
        rect.pivot = topLeft;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(LightManager))]
internal sealed class LightManagerInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Play Mode Controls", EditorStyles.boldLabel);

        LightManager manager = (LightManager)target;
        using (new EditorGUI.DisabledScope(!Application.isPlaying || !manager.isActiveAndEnabled))
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("On"))
            {
                manager.TurnOnLights();
                if (!manager.FlickerOnPowerOn &&
                    EditorUtility.DisplayDialog("Light Manager", "Flicker after turning on?", "Yes", "No"))
                    manager.FlickerLights();
            }

            if (GUILayout.Button("Off"))
                manager.TurnOffLights();
        }
    }
}
#endif