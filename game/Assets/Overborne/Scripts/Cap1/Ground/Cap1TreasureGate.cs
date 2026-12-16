using UnityEngine;

/// <summary>
/// Puerta con barrotes que bloquea la Sala de Tesoros hasta derrotar todas las oleadas.
/// </summary>
public sealed class Cap1TreasureGate : MonoBehaviour
{
    [SerializeField] Collider blockingCollider;
    [SerializeField] Renderer statusLightRenderer;
    [SerializeField] GameObject laserBeamsRoot;
    [SerializeField] float openDropDistance = 3.6f;
    [SerializeField] float openSpeed = 2.5f;

    Vector3 closedPos;
    Vector3 openPos;
    bool isOpen;

    void Awake()
    {
        closedPos = transform.position;
        openPos = closedPos + Vector3.down * openDropDistance;
        SetStatusColor(new Color(0.95f, 0.22f, 0.24f));
    }

    public void Configure(Collider blocker, Renderer lightRenderer, GameObject lasers = null)
    {
        blockingCollider = blocker;
        statusLightRenderer = lightRenderer;
        laserBeamsRoot = lasers;
    }

    public void OpenGate()
    {
        if (isOpen) return;
        isOpen = true;
        if (blockingCollider != null)
            blockingCollider.enabled = false;
        if (laserBeamsRoot != null)
            laserBeamsRoot.SetActive(false);
        SetStatusColor(new Color(0.24f, 0.92f, 0.58f));
    }

    void Update()
    {
        if (!isOpen) return;
        if ((transform.position - openPos).sqrMagnitude > 0.001f)
            transform.position = Vector3.MoveTowards(transform.position, openPos, openSpeed * Time.deltaTime);
    }

    void SetStatusColor(Color color)
    {
        if (statusLightRenderer == null || statusLightRenderer.sharedMaterial == null) return;
        var mat = new Material(statusLightRenderer.sharedMaterial) { color = color };
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.6f);
        }
        statusLightRenderer.sharedMaterial = mat;
    }
}
