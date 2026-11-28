using UnityEditor;
using UnityEngine;
using System.IO;

public class ShaderBundleBuilder
{
    [MenuItem("Nearsighted/Build Shader Bundle")]
    static void BuildShaderBundle()
    {
        string shaderFolder = "Assets/Nearsighted";
        string outputPath = "Bundles";

        if (!AssetDatabase.IsValidFolder(shaderFolder))
        {
            Debug.LogError($"找不到文件夹 {shaderFolder}！");
            return;
        }

        // 必须清理旧包，防止缓存残留
        if (Directory.Exists(outputPath))
            Directory.Delete(outputPath, true);
        Directory.CreateDirectory(outputPath);

        string[] shaderGuids = AssetDatabase.FindAssets("t:Shader", new[] { shaderFolder });

        foreach (string guid in shaderGuids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(assetPath);
            importer.assetBundleName = "nearsighted.shaderbundle";
            importer.SaveAndReimport();
            Debug.Log($"已标记打包资源: {assetPath}");
        }

        BuildPipeline.BuildAssetBundles(outputPath,
            BuildAssetBundleOptions.None,
            BuildTarget.StandaloneWindows64);

        Debug.Log($"打包完成 bundle：{Path.GetFullPath(outputPath)}");
    }
}