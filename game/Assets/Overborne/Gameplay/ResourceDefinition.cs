using UnityEngine;

[CreateAssetMenu(menuName = "Overborne/Recurso")]
public sealed class ResourceDefinition : ScriptableObject
{
    public enum GroundAction { None, RetiredWeapon, Tool, Heal, Scan }

    public string id;
    public string nombre;
    [TextArea] public string descripcion;
    public Color color = Color.white;
    public Texture2D icon;
    [Range(1, 2)] public int width = 1, height = 1;
    [Min(1)] public int stackLimit = 10;
    public bool material = true;
    public GroundAction action;
    [Min(0)] public int actionPower;
    [Min(0)] public float combustiblePorUnidad;
    [Min(0)] public float integrityPerUnit;
    public bool protectedNarrative;

    public int StackLimit => Mathf.Max(1, stackLimit);
    public bool CanShortcut => action is GroundAction.Tool or GroundAction.Heal or GroundAction.Scan;
    public bool IsEquipment => action == GroundAction.Tool;
    public bool IsRetiredWeapon => action == GroundAction.RetiredWeapon;
    internal static bool IsRetiredWeaponId(string id) => id == "carbine";
    public bool CanSell => !protectedNarrative && !IsRetiredWeapon && !IsRetiredWeaponId(id);
    public bool QuickDeposit => material && !CanShortcut && combustiblePorUnidad <= 0 && integrityPerUnit <= 0;
}
