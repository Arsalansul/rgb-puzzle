using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

// Re-runnable styling pass for the shared victory prefab. Does not rebuild scenes or audio.
public static class PolishVictoryWindow
{
    const string Art = "Assets/Game/Art/UI/Victory/";
    const string Prefab = "Assets/Game/Prefabs/UI/VictoryWindow.prefab";
    static Color Gold = new Color32(206, 153, 77, 255);
    static Color Cream = new Color32(255, 231, 189, 255);

    public static string Run()
    {
        AssetDatabase.Refresh();
        var regular = Font("OldStandard-Regular");
        var italic = Font("OldStandard-Italic");
        var surface = Texture("Leather", 512, 320, (x,y) => {
            float nx = x / 511f, ny = y / 319f;
            float light = Mathf.Max(0, 1 - Vector2.Distance(new Vector2(nx,ny), new Vector2(.48f,.65f)) * 1.5f);
            float grain = (Mathf.PerlinNoise(x * .75f,y * .75f) - .5f) * .035f;
            return new Color(.105f + light*.07f + grain, .064f+light*.035f+grain*.65f, .05f+light*.024f+grain*.5f,1);
        });
        var metal = Texture("Bronze", 256, 64, (x,y) => {
            float t=y/63f;
            float gleam = Mathf.Pow(Mathf.Max(0,1-Mathf.Abs(t-.9f)*15),2)*.22f;
            float grain=(Mathf.PerlinNoise(x*.6f,y*.8f)-.5f)*.045f;
            return new Color(.48f+t*.25f+gleam+grain,.25f+t*.24f+gleam+grain,.085f+t*.12f+gleam*.5f+grain,1);
        });
        var ring = Texture("MedallionRing", 256, 256, (x,y) => {
            float dx=(x-127.5f)/127.5f, dy=(y-127.5f)/127.5f, r=Mathf.Sqrt(dx*dx+dy*dy);
            float a=Mathf.Clamp01((1-r)*128)*Mathf.Clamp01((r-.86f)*128);
            float shine=.55f+.3f*dy-.15f*dx + .20f*Mathf.Cos((r-.86f)*90);
            return new Color(Mathf.Clamp01(.63f+shine*.34f),.30f+shine*.43f,.09f+shine*.32f,a);
        });
        var disk = Texture("MedallionFace", 256,256,(x,y)=>{
            float dx=(x-127.5f)/127.5f,dy=(y-127.5f)/127.5f,r=Mathf.Sqrt(dx*dx+dy*dy);
            float glow=Mathf.Max(0,1-r)*.10f+(Mathf.PerlinNoise(x*.5f,y*.5f)-.5f)*.025f;
            return new Color(.18f+glow,.095f+glow*.65f,.04f+glow*.3f,Mathf.Clamp01((1-r)*128));
        });
        var leaf = Texture("LaurelLeaf",64,32,(x,y)=>{
            float u=(x-31.5f)/31.5f,v=(y-15.5f)/15.5f;
            float edge=1-Mathf.Abs(u)-v*v;
            float shade=.68f+v*.18f;
            return new Color(shade,.43f+v*.12f,.17f+v*.06f,Mathf.Clamp01(edge*16));
        });
        var root=PrefabUtility.LoadPrefabContents(Prefab);
        try
        {
            var panel=Find(root.transform,"VictoryPanel");
            var content=Find(root.transform,"Content");
            panel.sizeDelta=new Vector2(940,530);
            panel.GetComponent<UnityEngine.UI.Image>().color=new Color32(60,36,23,255);
            SetRect(Find(root.transform,"BorderGap"),Vector2.zero,new Vector2(922,512));
            SetRect(Find(root.transform,"InnerBorder"),Vector2.zero,new Vector2(908,498));
            SetRect(content,Vector2.zero,new Vector2(904,494));
            var bg=content.GetComponent<UnityEngine.UI.Image>(); bg.sprite=surface; bg.color=Color.white;
            Find(root.transform,"InnerBorder").GetComponent<UnityEngine.UI.Image>().color=Gold;
            Find(root.transform,"BorderGap").GetComponent<UnityEngine.UI.Image>().color=new Color32(22,14,12,255);
            SetRect(Find(root.transform,"PanelShadow"),new Vector2(0,-12),new Vector2(954,544));

            // These decorations were behind opaque content. Keep the existing objects and references.
            var polish=Find(root.transform,"ReferencePolish");
            polish.SetAsLastSibling();
            foreach(var r in polish.GetComponentsInChildren<RectTransform>(true))
            {
                if(r.name.EndsWith("Top") && r.name.Contains("Frame") || r.name=="OuterGoldTop" || r.name=="InnerHighlightTop")
                { float edge=-r.anchoredPosition.y; r.sizeDelta=new Vector2(r.sizeDelta.x,r.name=="OuterFrameTop"?3:1); r.anchoredPosition=new Vector2(0,-edge); }
                if(r.name.StartsWith("OuterFrame") || r.name.StartsWith("InnerFrame")) r.gameObject.SetActive(false);
                if(r.name.StartsWith("OuterGold")) BorderEdge(r,8,2);
                if(r.name.StartsWith("InnerHighlight")) BorderEdge(r,21,1);
                if(r.name=="TopWarmth" || r.name=="BottomWarmth" || r.name=="SealInnerDark" || r.name=="SealOuterHalo") r.gameObject.SetActive(false);
            }
            SetRect(Find(root.transform,"Ornament"),new Vector2(0,204),new Vector2(7,7));
            SetRect(Find(root.transform,"OrnamentLineLeft"),new Vector2(-125,204),new Vector2(210,1));
            SetRect(Find(root.transform,"OrnamentLineRight"),new Vector2(125,204),new Vector2(210,1));
            var title=Find(root.transform,"Title").GetComponent<TMP_Text>();
            StyleText(title,regular,42,FontStyles.Normal); title.characterSpacing=1;
            SetRect(title.rectTransform,new Vector2(0,146),new Vector2(850,66));
            var subtitle=Find(root.transform,"Subtitle").GetComponent<TMP_Text>();
            StyleText(subtitle,italic,30,FontStyles.Normal);
            SetRect(subtitle.rectTransform,new Vector2(0,95),new Vector2(780,44));
            var seal=Find(root.transform,"CompletionSeal");
            SetRect(seal,new Vector2(0,-24),new Vector2(158,158));
            seal.GetComponent<UnityEngine.UI.Image>().sprite=ring;
            seal.GetComponent<UnityEngine.UI.Image>().color=Color.white;
            var fill=Find(root.transform,"SealFill"); SetRect(fill,Vector2.zero,new Vector2(137,137));
            fill.GetComponent<UnityEngine.UI.Image>().sprite=disk; fill.GetComponent<UnityEngine.UI.Image>().color=Color.white;
            var percent=Find(root.transform,"Percent").GetComponent<TMP_Text>();
            StyleText(percent,regular,48,FontStyles.Normal); SetRect(percent.rectTransform,new Vector2(0,-3),new Vector2(145,68));
            var reveal=Find(root.transform,"SealRingReveal");
            reveal.SetParent(content,false); SetRect(reveal,new Vector2(0,-24),new Vector2(158,158));
            reveal.GetComponent<UnityEngine.UI.Image>().sprite=ring; reveal.GetComponent<UnityEngine.UI.Image>().color=Color.white;
            foreach(var r in polish.GetComponentsInChildren<RectTransform>(true).Where(r=>r.name.StartsWith("Laurel_")))
            {
                var parts=r.name.Split('_'); int side=int.Parse(parts[1]),i=int.Parse(parts[2]);
                float a=(i*17+10)*Mathf.Deg2Rad;
                SetRect(r,new Vector2(side*(72+Mathf.Sin(a)*47),-99+i*25),new Vector2(33,13));
                r.localRotation=Quaternion.Euler(0,0,side*(48-i*20));
                var img=r.GetComponent<UnityEngine.UI.Image>(); img.sprite=leaf; img.color=Color.white;
            }
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<12;i++)
            {
                float a0=Mathf.Lerp(-70,40,i/12f)*Mathf.Deg2Rad;
                float a1=Mathf.Lerp(-70,40,(i+1)/12f)*Mathf.Deg2Rad;
                var p0=new Vector2(side*(48+66*Mathf.Cos(a0)),-26+78*Mathf.Sin(a0));
                var p1=new Vector2(side*(48+66*Mathf.Cos(a1)),-26+78*Mathf.Sin(a1));
                string name="LaurelStem"+side+"_"+i;
                var stem=polish.Find(name) as RectTransform;
                if(!stem) { stem=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Image)).GetComponent<RectTransform>();stem.SetParent(polish,false); }
                SetRect(stem,(p0+p1)*.5f,new Vector2(Vector2.Distance(p0,p1)+1,1.3f));
                stem.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(p1.y-p0.y,p1.x-p0.x)*Mathf.Rad2Deg);
                var img=stem.GetComponent<UnityEngine.UI.Image>();img.color=new Color32(157,111,51,210);img.raycastTarget=false;
            }
            var buttons=content.Find("Actions") as RectTransform;
            if(!buttons) { buttons=new GameObject("Actions",typeof(RectTransform),typeof(CanvasGroup)).GetComponent<RectTransform>(); buttons.SetParent(content,false); }
            SetRect(buttons,Vector2.zero,content.sizeDelta);
            StyleButton(Find(root.transform,"VictoryGalleryButton"),buttons,true,regular,metal);
            StyleButton(Find(root.transform,"VictoryMenuButton"),buttons,false,regular,surface);
            var so=new SerializedObject(root.GetComponent<RGBPixelCanvas.UI.VictoryView>());
            so.FindProperty("buttonRoot").objectReferenceValue=buttons;
            so.FindProperty("buttonGroup").objectReferenceValue=buttons.GetComponent<CanvasGroup>();
            so.ApplyModifiedPropertiesWithoutUndo();
            // Content previously doubled as the fading button group, fading the entire heading twice.
            var oldGroup=content.GetComponent<CanvasGroup>(); if(oldGroup) Object.DestroyImmediate(oldGroup);
            PrefabUtility.SaveAsPrefabAsset(root,Prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        AssetDatabase.SaveAssets();
        return "Victory prefab styled; scene and audio untouched.";
    }
    static RectTransform Find(Transform root,string name) => root.GetComponentsInChildren<RectTransform>(true).First(r=>r.name==name);
    static void SetRect(RectTransform r,Vector2 p,Vector2 size) { r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f); r.anchoredPosition=p; r.sizeDelta=size; }
    static void StyleText(TMP_Text t,TMP_FontAsset font,float size,FontStyles style) { t.font=font;t.fontSize=size;t.fontStyle=style;t.color=Cream;t.enableAutoSizing=false;t.textWrappingMode=TextWrappingModes.NoWrap; }
    static void BorderEdge(RectTransform r,float inset,float width)
    {
        bool top=r.name.EndsWith("Top"),bottom=r.name.EndsWith("Bottom"),left=r.name.EndsWith("Left");
        if(top||bottom) { r.anchorMin=new Vector2(0,top?1:0);r.anchorMax=new Vector2(1,top?1:0);r.pivot=new Vector2(.5f,top?1:0);r.sizeDelta=new Vector2(-inset*2,width);r.anchoredPosition=new Vector2(0,top?-inset:inset); }
        else { r.anchorMin=new Vector2(left?0:1,0);r.anchorMax=new Vector2(left?0:1,1);r.pivot=new Vector2(left?0:1,.5f);r.sizeDelta=new Vector2(width,-inset*2);r.anchoredPosition=new Vector2(left?inset:-inset,0); }
        r.GetComponent<UnityEngine.UI.Image>().color=Gold;
    }
    static void StyleButton(RectTransform r,RectTransform parent,bool primary,TMP_FontAsset font,Sprite sprite)
    {
        r.SetParent(parent,false); SetRect(r,new Vector2(primary?-164:177,-181),new Vector2(primary?318:290,64));
        var image=r.GetComponent<UnityEngine.UI.Image>();image.color=Gold;
        foreach(var effect in r.GetComponents<UnityEngine.UI.Shadow>()) Object.DestroyImmediate(effect);
        var shadow=r.gameObject.AddComponent<UnityEngine.UI.Shadow>();shadow.effectDistance=new Vector2(0,-5);shadow.effectColor=new Color(0,0,0,.4f);
        var fill=r.Find("Fill").GetComponent<UnityEngine.UI.Image>();fill.sprite=sprite;fill.color=Color.white;SetRect(fill.rectTransform,Vector2.zero,r.sizeDelta-new Vector2(4,4));
        var label=r.GetComponentInChildren<TMP_Text>(true);StyleText(label,font,30,FontStyles.Normal);SetRect(label.rectTransform,new Vector2(0,-1),r.sizeDelta-new Vector2(16,6));
        var b=r.GetComponent<UnityEngine.UI.Button>();b.targetGraphic=fill;
        var colors=b.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1.2f,1.15f,1.05f);colors.selectedColor=new Color(1.12f,1.08f,1);colors.pressedColor=new Color(.72f,.65f,.53f);colors.fadeDuration=.14f;b.colors=colors;
    }
    static TMP_FontAsset Font(string name)
    {
        string path=Art+name+" SDF.asset";var existing=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);if(existing)return existing;
        var font=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(Art+name+".ttf"),64,8,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic);
        font.name=name+" SDF";AssetDatabase.CreateAsset(font,path);
        AssetDatabase.AddObjectToAsset(font.material,font);
        foreach(var atlas in font.atlasTextures)AssetDatabase.AddObjectToAsset(atlas,font);
        font.TryAddCharacters(string.Concat(Enumerable.Range(32,95).Concat(Enumerable.Range(0x400,256)).Select(c=>(char)c)));
        EditorUtility.SetDirty(font);return font;
    }
    static Sprite Texture(string name,int width,int height,Func<int,int,Color> pixel)
    {
        var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);
        var pixels=new Color[width*height];for(int y=0;y<height;y++)for(int x=0;x<width;x++)pixels[y*width+x]=pixel(x,y);
        tex.SetPixels(pixels);tex.Apply();string path=Art+name+".png";File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
