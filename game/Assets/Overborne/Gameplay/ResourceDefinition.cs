using UnityEngine;

[CreateAssetMenu(menuName = "Overborne/Recurso")]
public sealed class ResourceDefinition : ScriptableObject
{
    public string id;
    public string nombre;
    [TextArea] public string descripcion;
    public Color color = Color.white;
    [Min(0)] public float combustiblePorUnidad;
    [Min(0)] public float integrityPerUnit;
}
