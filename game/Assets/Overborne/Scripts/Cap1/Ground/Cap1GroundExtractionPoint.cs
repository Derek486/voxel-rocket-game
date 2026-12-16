using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Punto de retorno a la nave en niveles a pie (Recolección y Combate por Oleadas).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class Cap1GroundExtractionPoint : MonoBehaviour
{
    [SerializeField] bool unlocked = true;
    [SerializeField] Renderer indicatorRenderer;

    bool playerInside;
    bool extracted;

    public bool IsUnlocked => unlocked;

    public event Action OnExtracted;
    public event Action<bool> OnPlayerProximityChanged;

    void Awake()
    {
        var col = GetComponent<BoxCollider>();
        col.isTrigger = true;
        if (col.size.sqrMagnitude < 1f)
            col.size = new Vector3(4.5f, 3f, 4.5f);
        RefreshVisual();
    }

    public void SetUnlocked(bool value)
    {
        unlocked = value;
        RefreshVisual();
    }

    void RefreshVisual()
    {
        if (indicatorRenderer == null) return;
        Color c = unlocked ? new Color(0.24f, 0.90f, 0.58f) : new Color(0.95f, 0.35f, 0.30f);
        if (indicatorRenderer.sharedMaterial != null)
        {
            var mat = new Material(indicatorRenderer.sharedMaterial) { color = c };
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", c * 1.4f);
            }
            indicatorRenderer.sharedMaterial = mat;
        }
    }

    void Update()
    {
        if (extracted || !unlocked || !playerInside)
            return;

        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame)
            TriggerExtraction();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other == null || other.GetComponentInParent<Cap1GroundPlayerController>() == null) return;
        playerInside = true;
        OnPlayerProximityChanged?.Invoke(true);
    }

    void OnTriggerExit(Collider other)
    {
        if (other == null || other.GetComponentInParent<Cap1GroundPlayerController>() == null) return;
        playerInside = false;
        OnPlayerProximityChanged?.Invoke(false);
    }

    public void TriggerExtraction()
    {
        if (extracted || !unlocked) return;
        extracted = true;

        if (Cap1RunManager.Instance != null)
            Cap1RunManager.Instance.Session.CompleteCurrentNode();

        OnExtracted?.Invoke();
    }
}
