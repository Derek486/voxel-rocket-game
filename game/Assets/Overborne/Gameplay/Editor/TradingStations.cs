using UnityEditor;
using UnityEngine;
using static PlaygroundFactory;

internal static class TradingStations
{
    const string Catalogs = "Gameplay/Content/Comercio/";

    internal static void OrbitCache(Transform orbit, Material steel, Material amber, bool physicalPresentation = false)
    {
        var cache = Group(orbit, "Depósito de Credits", new Vector3(-1.8f, .58f, -4));
        Trigger(cache, new Vector3(1.1f, 1.2f, 1.1f));
        Cube(cache, "Estuche blindado", new Vector3(0, -.31f, 0), new Vector3(.62f, .48f, .46f), steel);
        Cube(cache, "Sello de reserva", new Vector3(0, -.23f, -.24f), new Vector3(.34f, .12f, .04f), amber);
        var pickup = cache.gameObject.AddComponent<CreditPickup>();
        Set(pickup, "rewardId", "orbita:deposito");
        Set(pickup, "amount", 65);
        Set(pickup, "physicalPresentation", physicalPresentation);
    }

    internal static void Vesper(Transform location, Material steel, Material trim, Material cyan, Material orange) =>
        Terminal(location, new Vector3(4, .85f, -4), "Vesper", steel, trim, cyan, orange,
            new Bounds(new Vector3(25, 2, 4), new Vector3(86, 9, 10)));

    internal static void Ader(Transform location, Material steel, Material trim, Material cyan, Material orange)
    {
        string path = Root + "/" + Catalogs + "Ader.asset";
        if (!AssetDatabase.LoadAssetAtPath<MerchantCatalog>(path))
        {
            var station = Object.Instantiate(Load<MerchantCatalog>(Catalogs + "Vesper.asset"));
            Set(station, "id", "ader-mantenimiento");
            Set(station, "displayName", "Ader · Mantenimiento");
            Save(station, path);
        }
        Terminal(location, new Vector3(4, .85f, -4), "Ader", steel, trim, cyan, orange,
            new Bounds(new Vector3(-8, 2, 4), new Vector3(18, 9, 10)));
    }

    internal static void Neral(Transform location, Material steel, Material trim, Material cyan, Material orange) =>
        FieldEngineering(location, "Neral", "neral-taller", "Taller de Neral", steel, trim, cyan, orange);

    internal static void K17(Transform location, Material steel, Material trim, Material cyan, Material orange) =>
        FieldEngineering(location, "K17", "k17-servicio", "Banco de servicio K-17", steel, trim, cyan, orange);

    static void FieldEngineering(Transform location, string asset, string id, string display,
        Material steel, Material trim, Material cyan, Material orange)
    {
        string path = Root + "/" + Catalogs + asset + ".asset";
        if (!AssetDatabase.LoadAssetAtPath<MerchantCatalog>(path))
        {
            var station = ScriptableObject.CreateInstance<MerchantCatalog>();
            Set(station, "id", id);
            Set(station, "displayName", display);
            Set(station, "engineering", true);
            Save(station, path);
        }
        Terminal(location, new Vector3(6, .85f, -3.4f), asset, steel, trim, cyan, orange,
            new Bounds(new Vector3(-10, 2, 3.4f), new Vector3(18, 9, 10)));
    }

    internal static void Playground(Transform hangar, Material steel, Material trim, Material cyan, Material orange) =>
        Terminal(hangar, new Vector3(-3.9f, .85f, -6.5f), "Playground", steel, trim, cyan, orange,
            new Bounds(new Vector3(3.9f, 2, 2.6f), new Vector3(17, 8, 9)));

    internal static void Kael(Transform location)
    {
        var root = Group(location, "Prospector de Kael", new Vector3(6.2f, .85f, -4.6f));
        Trigger(root, new Vector3(1.2f, 1.65f, 1.2f));
        var pivot = Group(root, "Androide de salvamento", Vector3.down * .85f);
        pivot.localRotation = Quaternion.Euler(0, 165, 0);
        var rig = new PlaygroundFactory().InstantiateModel("Penitent_Censer", pivot, "Rig voxel", reuseMaterials: true);
        var animation = rig.GetComponent<Animation>();
        if (animation != null) animation.playAutomatically = false;
        foreach (var clip in AnimationUtility.GetAnimationClips(rig))
            if (clip.name == "Idle") { clip.SampleAnimation(rig, 0); break; }
        var merchant = root.gameObject.AddComponent<Merchant>();
        Set(merchant, "catalog", Load<MerchantCatalog>(Catalogs + "Kael.asset"));
        SetServiceArea(merchant, new Bounds(new Vector3(-19.2f, 2, 4.6f), new Vector3(18, 9, 10)));
    }

    static void Terminal(Transform parent, Vector3 position, string catalogName,
        Material steel, Material trim, Material cyan, Material orange, Bounds serviceArea)
    {
        var catalog = Load<MerchantCatalog>(Catalogs + catalogName + ".asset");
        var root = Group(parent, catalog.DisplayName, position);
        Trigger(root, new Vector3(1.35f, 1.65f, 1.25f));
        Cube(root, "Zócalo", new Vector3(0, -.72f, 0), new Vector3(1.12f, .26f, .82f), trim);
        Cube(root, "Carcasa del terminal", new Vector3(0, -.05f, 0), new Vector3(.90f, 1.38f, .65f), steel, true);
        Cube(root, "Cabezal escalonado", new Vector3(0, .47f, -.03f), new Vector3(1.10f, .44f, .73f), trim);
        Cube(root, "Pantalla", new Vector3(0, .46f, -.41f), new Vector3(.77f, .25f, .04f), cyan);
        Cube(root, "Banda de servicio", new Vector3(0, .02f, -.34f), new Vector3(.71f, .10f, .04f), orange);
        var merchant = root.gameObject.AddComponent<Merchant>();
        Set(merchant, "catalog", catalog);
        SetServiceArea(merchant, serviceArea);
    }

    static void SetServiceArea(Merchant merchant, Bounds serviceArea)
    {
        var serialized = new SerializedObject(merchant);
        serialized.FindProperty("serviceArea").boundsValue = serviceArea;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
