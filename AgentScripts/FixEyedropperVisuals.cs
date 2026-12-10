using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FixEyedropperVisuals
{
    public static string Apply()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(Application.isPlaying || scene.name!="BrushGym" || scene.isDirty)throw new Exception("Requires saved BrushGym in Edit mode");
        const string path="Assets/Game/Art/UI/EyedropperIcon.png";
        // White, antialiased geometric pipette on transparent pixels. Tint stays in uGUI.
        var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);
        var pixels=new Color32[128*128];
        for(int y=0;y<128;y++)for(int x=0;x<128;x++)
        {
            int coverage=0;
            for(int sy=0;sy<4;sy++)for(int sx=0;sx<4;sx++)
            {
                float px=x+(sx+.5f)/4,py=y+(sy+.5f)/4;
                float along=(px+py)*.70710678f,across=(px-py)*.70710678f;
                bool stem=along>=32 && along<=110 && Mathf.Abs(across)<=8;
                bool hollow=along>=48 && along<=104 && Mathf.Abs(across)<3;
                bool tip=along>=24 && along<32 && Mathf.Abs(across)<(along-24);
                bool guard=along>=106 && along<=116 && Mathf.Abs(across)<=23;
                bool bulb=(along>=115 && along<=143 && Mathf.Abs(across)<=13) || ((along-143)*(along-143)+across*across<=169);
                if((stem&&!hollow)||tip||guard||bulb)coverage++;
            }
            pixels[y*128+x]=new Color32(255,255,255,(byte)(coverage*255/16));
        }
        texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
        importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
        importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
        var button=GameObject.Find("Eyedropper").GetComponent<Button>();
        var image=button.GetComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);image.type=Image.Type.Simple;image.preserveAspect=true;image.color=new Color(.9f,.8f,.6f);
        foreach(var label in button.GetComponentsInChildren<TMP_Text>(true))label.gameObject.SetActive(false);
        var outline=button.GetComponent<Outline>();outline.effectDistance=new Vector2(1,-1);outline.enabled=false;
        var hint=GameObject.Find("EyedropperHint").GetComponent<TMP_Text>();
        hint.rectTransform.sizeDelta=new Vector2(252,140);hint.textWrappingMode=TextWrappingModes.NoWrap;
        hint.enableAutoSizing=true;hint.fontSize=22;hint.fontSizeMax=22;hint.fontSizeMin=18;hint.lineSpacing=12;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Pipette sprite assigned; explicit three lines, no word wrapping";
    }
}
