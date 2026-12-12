using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Localization;
using RGBPixelCanvas.Painting;

public static class ImportLargeGallery
{
    public static string Run()
    {
        if(EditorApplication.isPlaying)throw new Exception("Requires Edit Mode");
        string[] names={"sunset-dog","floral-garden"};
        string[] ru={"Пёс на закате","Цветущий сад"},en={"Sunset dog","Floral garden"};
        var catalog=AssetDatabase.LoadAssetAtPath<GalleryCatalog>("Assets/Game/Data/GalleryCatalog.asset");
        var so=new SerializedObject(catalog);var entries=so.FindProperty("entries");
        var tables=LocalizationEditorSettings.GetStringTableCollection("UI");
        var report=new System.Text.StringBuilder();
        for(int n=0;n<names.Length;n++)
        {
            var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
            source.LoadImage(File.ReadAllBytes("Docs/Art/Gallery/"+names[n]+"-source.jpg"));
            int width=256,height=Mathf.RoundToInt(256f*source.height/source.width);
            var src=source.GetPixels32();var output=new Color32[width*height];
            // Box reduction suppresses JPEG/paper grain while retaining the supplied composition.
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int x0=x*source.width/width,x1=(x+1)*source.width/width;
                int y0=y*source.height/height,y1=(y+1)*source.height/height;
                long r=0,g=0,b=0;int count=0;
                for(int sy=y0;sy<y1;sy++)for(int sx=x0;sx<x1;sx++){var c=src[sy*source.width+sx];r+=c.r;g+=c.g;b+=c.b;count++;}
                output[y*width+x]=new Color32((byte)(r/count),(byte)(g/count),(byte)(b/count),255);
            }
            var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);texture.SetPixels32(output);texture.Apply();
            string path="Assets/Game/Art/Gallery/"+names[n]+".png";
            File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(source);UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;
            importer.isReadable=true;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            string key="gallery."+names[n];int index=-1;
            for(int i=0;i<entries.arraySize;i++)if(entries.GetArrayElementAtIndex(i).FindPropertyRelative("titleKey").stringValue==key)index=i;
            if(index<0){index=entries.arraySize;entries.arraySize++;}
            var e=entries.GetArrayElementAtIndex(index);e.FindPropertyRelative("titleKey").stringValue=key;
            e.FindPropertyRelative("target").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            foreach(var table in tables.StringTables){table.AddEntry(key,table.LocaleIdentifier.Code=="ru"?ru[n]:en[n]);EditorUtility.SetDirty(table);}
            report.AppendLine(names[n]+": "+width+"x"+height+", "+output.Length+" cells");
        }
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(tables.SharedData);AssetDatabase.SaveAssets();
        if(catalog.Entries.Select(e=>e.CreatePuzzle().Id).Distinct().Count()!=catalog.Entries.Count)throw new Exception("Duplicate puzzle");
        return report+"Unique puzzles: "+catalog.Entries.Count;
    }
}
