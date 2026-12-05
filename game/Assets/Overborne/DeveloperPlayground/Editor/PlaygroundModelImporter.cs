using System;
using UnityEditor;
using UnityEngine;

internal sealed class PlaygroundModelImporter : AssetPostprocessor
{
    internal const string Models = PlaygroundFactory.Lab + "/Modelos";
    bool IsPlaygroundModel => assetPath.StartsWith(Models + "/", StringComparison.Ordinal);

    void OnPreprocessTexture()
    {
        if (!IsPlaygroundModel) return;
        var importer = (TextureImporter)assetImporter;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
    }

    void OnPreprocessModel()
    {
        if (!IsPlaygroundModel) return;
        var importer = (ModelImporter)assetImporter;
        bool animated = !assetPath.EndsWith("/Cohete_Expedicion.fbx", StringComparison.Ordinal);
        importer.importAnimation = animated;
        importer.animationType = animated ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importCameras = false;
        importer.importLights = false;
    }

    void OnPostprocessAnimation(GameObject root, AnimationClip clip)
    {
        if (!IsPlaygroundModel) return;
        clip.wrapMode = clip.name is "Idle" or "Move" or "Walk" or "Run" or "Cockpit_Seated"
            ? WrapMode.Loop : WrapMode.ClampForever;
    }
}
