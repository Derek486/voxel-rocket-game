using UnityEngine;

[CreateAssetMenu(menuName = "Overborne/Recurso")]
public sealed class ResourceDefinition : ScriptableObject
{
    public string id;
    public string nombre;
    [TextArea] public string descripcion;
    public Color color = Color.white;
    public Texture2D icon;
    [Range(1, 2)] public int width = 1, height = 1;
    [Min(1)] public int stackLimit = 10;
    [Min(0)] public int healingPerUnit;
    [Min(0)] public float combustiblePorUnidad, integrityPerUnit;
    public bool protectedNarrative;

    public int StackLimit => Mathf.Max(1, stackLimit);
    internal bool IsConsumable => healingPerUnit > 0 || combustiblePorUnidad > 0 || integrityPerUnit > 0;
    public bool IsRetired => IsRetiredId(id);
    internal static bool IsRetiredId(string id) => id is "carbine" or "scanner" or "beacon";
    public bool CanSell => !protectedNarrative && !IsRetired;
}
