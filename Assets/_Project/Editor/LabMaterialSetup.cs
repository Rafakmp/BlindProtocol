using UnityEditor;
using UnityEngine;

// One-shot creation of the textured laboratory materials. Material assets keep the
// normal-map and emission shader variants in player builds.
public static class LabMaterialSetup
{
    private const string Textures = "Assets/_Project/Art/Textures/ambientCG/";
    private const string Output = "Assets/_Project/Art/Resources/BlindProtocol/Materials";

    [MenuItem("Blind Protocol/Create laboratory materials")]
    public static void Create()
    {
        if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder("Assets/_Project/Art/Resources/BlindProtocol", "Materials");
        Make("LabFloorTile", "Tiles107", 0f, .42f);
        Make("LabFloorPlate", "MetalPlates006", .55f, .38f);
        Make("LabWall", "Concrete034", 0f, .18f);
        Make("LabMetal", "Metal032", .7f, .42f);
        Material glow = Save("LabEmissive");
        glow.EnableKeyword("_EMISSION");
        glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        glow.SetColor("_EmissionColor", Color.white * .5f);
        AssetDatabase.SaveAssets();
    }

    private static Material Save(string name)
    {
        string path = Output + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.enableInstancing = true;
        return material;
    }

    private static void Make(string name, string texture, float metallic, float smoothness)
    {
        string normalPath = Textures + texture + "_Normal.jpg";
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        Material material = Save(name);
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + texture + "_Color.jpg"));
        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
        material.SetFloat("_BumpScale", .8f);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);
    }
}
