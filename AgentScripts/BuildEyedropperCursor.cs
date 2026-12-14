using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using RGBPixelCanvas.UI;
using RGBPixelCanvas.Input;

public static class BuildEyedropperCursor
{
    static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
    {var so=new SerializedObject(target);so.FindProperty(field).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
    public static string Build()
    {
        var scene=EditorSceneManager.GetActiveScene();if(Application.isPlaying||scene.name!="BrushGym"||scene.isDirty)throw new Exception("Requires saved BrushGym");
        const string path="Assets/Game/Art/UI/EyedropperCursor.png";
        var source=new Texture2D(2,2);source.LoadImage(File.ReadAllBytes("Assets/Game/Art/UI/EyedropperIcon.png"));
        var small=new Texture2D(32,32,TextureFormat.RGBA32,false);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)small.SetPixel(x,y,source.GetPixelBilinear((x+.5f)/32,(y+.5f)/32));
        small.Apply();File.WriteAllBytes(path,small.EncodeToPNG());UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(small);
        AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType=TextureImporterType.Cursor;importer.isReadable=true;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        var host=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();var cursor=host.GetComponent<EyedropperCursor>() ?? host.gameObject.AddComponent<EyedropperCursor>();
        Set(cursor,"input",UnityEngine.Object.FindAnyObjectByType<CanvasNavigationInput>());Set(cursor,"surface",UnityEngine.Object.FindAnyObjectByType<CanvasPointerInput>());
        Set(cursor,"navigation",UnityEngine.Object.FindAnyObjectByType<CanvasNavigationController>());Set(cursor,"cursorTexture",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
        Set(cursor,"brushTexture",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/UI/BrushCursor.png"));Set(host,"eyedropperCursor",cursor);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "32px cursor wired; hotspot at pipette tip";
    }
}
