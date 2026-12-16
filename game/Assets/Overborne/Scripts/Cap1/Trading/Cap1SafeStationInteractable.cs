using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum Cap1StationKind
{
    MerchantNpc,
    WorkshopTerminal
}

/// <summary>
/// Estación interactuable en zonas seguras (NPC Comerciante o Mesa de Taller).
/// Muestra una etiqueta flotante 3D sobre el NPC/estación y abre la interfaz al pulsar [E].
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public sealed class Cap1SafeStationInteractable : MonoBehaviour
{
    [SerializeField] Cap1StationKind stationKind = Cap1StationKind.MerchantNpc;
    [SerializeField] string overheadTag = "[Vigilante] Comerciante";
    [SerializeField] float labelHeight = 2.65f;
    [SerializeField] bool facePlayer = true;

    Transform labelTransform;
    Cap1GroundPlayerController nearbyPlayer;
    Animation legacyAnim;
    bool modalOpen;

    public Cap1StationKind StationKind => stationKind;
    public string OverheadTag => overheadTag;

    public event Action<Cap1SafeStationInteractable> OnInteractRequested;
    public event Action<bool, Cap1SafeStationInteractable> OnProximityChanged;

    void Awake()
    {
        var col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        if (col.radius < 2.2f)
            col.radius = 2.8f;

        legacyAnim = GetComponentInChildren<Animation>();
        CreateFloatingTag();
    }

    public void Configure(Cap1StationKind kind, string tagText, float height = 2.65f, bool shouldFacePlayer = true)
    {
        stationKind = kind;
        overheadTag = tagText;
        labelHeight = height;
        facePlayer = shouldFacePlayer;
    }

    void CreateFloatingTag()
    {
        if (string.IsNullOrWhiteSpace(overheadTag)) return;

        var existing = transform.Find("OverheadTag");
        if (existing != null)
        {
            labelTransform = existing;
            return;
        }

        var tagGo = new GameObject("OverheadTag");
        tagGo.transform.SetParent(transform, false);
        tagGo.transform.localPosition = new Vector3(0f, labelHeight, 0f);

        var tm = tagGo.AddComponent<TextMesh>();
        tm.text = overheadTag;
        tm.characterSize = 0.14f;
        tm.fontSize = 36;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = stationKind == Cap1StationKind.MerchantNpc
            ? new Color(0.98f, 0.78f, 0.30f)
            : new Color(0.28f, 0.88f, 1.0f);

        labelTransform = tagGo.transform;
    }

    public void SetModalOpen(bool open)
    {
        modalOpen = open;
    }

    void Update()
    {
        if (legacyAnim != null && !legacyAnim.isPlaying)
        {
            if (legacyAnim.GetClip("Reposo") != null) legacyAnim.CrossFade("Reposo", 0.15f);
            else if (legacyAnim.GetClip("Alerta") != null) legacyAnim.CrossFade("Alerta", 0.15f);
        }

        if (labelTransform != null && Camera.main != null)
        {
            Vector3 lookDir = labelTransform.position - Camera.main.transform.position;
            if (lookDir.sqrMagnitude > 0.01f)
                labelTransform.rotation = Quaternion.LookRotation(lookDir);
        }

        if (nearbyPlayer == null) return;

        if (facePlayer)
        {
            Vector3 toPlayer = nearbyPlayer.transform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.04f)
            {
                Quaternion rot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rot, Time.deltaTime * 6f);
            }
        }

        if (modalOpen) return;

        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
            OnInteractRequested?.Invoke(this);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null) return;
        var p = other.GetComponentInParent<Cap1GroundPlayerController>();
        if (p == null) return;
        nearbyPlayer = p;
        OnProximityChanged?.Invoke(true, this);
    }

    void OnTriggerExit(Collider other)
    {
        if (other == null) return;
        var p = other.GetComponentInParent<Cap1GroundPlayerController>();
        if (p == null || p != nearbyPlayer) return;
        nearbyPlayer = null;
        OnProximityChanged?.Invoke(false, this);
    }
}
