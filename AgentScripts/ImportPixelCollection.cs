using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Localization;
using RGBPixelCanvas.Painting;

// Technical atlas slicing and palette reduction; the cleaned source is retained in Docs/Art/Gallery.
public static class ImportPixelCollection
{
    static readonly string[] Names={"bandage","cherries","strawberry","pink-ghost","little-penguin","music-note","warning","star","love-message","basketball","daisy","corn","jellyfish"};
    static readonly string[] Ru={"Пластырь","Вишня","Клубника","Привидение","Пингвин-малыш","Нота","Внимание!","Звезда","Послание","Баскетбол","Ромашка","Кукуруза","Медуза"};
    static readonly string[] En={"Bandage","Cherries","Strawberry","Pink ghost","Little penguin","Music note","Warning!","Star","Love message","Basketball","Daisy","Corn","Jellyfish"};
    public static string Run()
    {
        if(EditorApplication.isPlaying)throw new Exception("Requires Edit Mode");
        var source=new Texture2D(2,2,TextureFormat.RGBA32,false);
        source.LoadImage(File.ReadAllBytes("Docs/Art/Gallery/pixel-collection-clean-atlas.png"));
        var palette="000000 34343C 62616B FFFFF0 DDDCCF FFCC34 F39A20 D76B17 F04143 B92537 791F32 F36CA8 C43B80 8C326A F9B5CA 358544 78B84A B4D45F".Split(' ').Select(h=>{ColorUtility.TryParseHtmlString("#"+h,out var c);return (Color32)c;}).ToArray();
        const int size=32;
        var catalog=AssetDatabase.LoadAssetAtPath<GalleryCatalog>("Assets/Game/Data/GalleryCatalog.asset");
        var serialized=new SerializedObject(catalog);var entries=serialized.FindProperty("entries");
        var tables=LocalizationEditorSettings.GetStringTableCollection("UI");
        var report=new System.Text.StringBuilder();
        try
        {
            for(int n=0;n<Names.Length;n++)
            {
                var pixels=new Color32[size*size];int column=n%4,row=n/4;
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    int sx=(int)((column+(x+.5f)/size)*source.width/4f);
                    int sy=(int)(((3-row)+(y+.5f)/size)*source.height/4f);
                    Color32 c=source.GetPixel(sx,sy);int best=0,distance=int.MaxValue;
                    int high=Math.Max(c.r,Math.Max(c.g,c.b)),low=Math.Min(c.r,Math.Min(c.g,c.b));
                    bool neutral=high-low<32;
                    for(int i=0;i<(neutral?5:palette.Length);i++) { int dr=c.r-palette[i].r,dg=c.g-palette[i].g,db=c.b-palette[i].b;int d=dr*dr+dg*dg+db*db;if(d<distance){distance=d;best=i;} }
                    pixels[y*size+x]=palette[best];
                }
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);texture.SetPixels32(pixels);texture.Apply();
                string path="Assets/Game/Art/Gallery/"+Names[n]+".png";
                File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;
                importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;
                importer.isReadable=true;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
                string key="gallery."+Names[n];int index=-1;
                for(int i=0;i<entries.arraySize;i++)if(entries.GetArrayElementAtIndex(i).FindPropertyRelative("titleKey").stringValue==key)index=i;
                if(index<0){index=entries.arraySize;entries.arraySize++;}
                var entry=entries.GetArrayElementAtIndex(index);entry.FindPropertyRelative("titleKey").stringValue=key;
                entry.FindPropertyRelative("target").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                foreach(var table in tables.StringTables){table.AddEntry(key,table.LocaleIdentifier.Code=="ru"?Ru[n]:En[n]);EditorUtility.SetDirty(table);}
                report.AppendLine(Names[n]+": 32x32, "+pixels.Distinct().Count()+" colors");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(tables.SharedData);AssetDatabase.SaveAssets();
            var ids=catalog.Entries.Select(e=>e.CreatePuzzle().Id).ToArray();
            if(ids.Distinct().Count()!=ids.Length)throw new Exception("Duplicate puzzle IDs");
            if(catalog.Entries.Count(e=>e.TitleKey=="gallery.heart")!=1)throw new Exception("Existing heart changed");
            return report+"Total entries: "+ids.Length+"; unique IDs verified; original heart retained, no new heart.";
        }
        finally { UnityEngine.Object.DestroyImmediate(source); }
    }
}
