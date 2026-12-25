using UnityEditor;

namespace PrisonBreak
{
    /// <summary>Import settings for the avatar models and textures in Assets/Resources/Avatars.</summary>
    public class AvatarImport : AssetPostprocessor
    {
        const string Root = "Assets/Resources/Avatars/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var m = (ModelImporter)assetImporter;
            m.animationType = ModelImporterAnimationType.Generic;   // keeps the skeleton; the game moves the bones itself
            m.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            m.importAnimation = false;
            m.importBlendShapes = false;
            m.importCameras = false;
            m.importLights = false;
            m.optimizeGameObjects = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var t = (TextureImporter)assetImporter;
            t.maxTextureSize = 1024;
            t.alphaIsTransparency = assetPath.Contains("opacity");
        }
    }
}
