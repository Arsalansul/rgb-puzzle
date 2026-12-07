using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using RGBPixelCanvas.UI;

public static class BuildPuzzleCreation
{
    static readonly Color Gold = new Color32(190,153,95,255), Panel = new Color32(32,33,36,255), Ink = new Color32(234,222,202,255);
    static TMP_FontAsset font;
    static RectTransform Rect(string name, Transform parent, float x,float y,float w,float h)
    {
        var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f); r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(w,h); return r;
    }
    static UnityEngine.UI.Image Image(RectTransform r,Color color,bool hit=false)
    { var image=r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color=color; image.raycastTarget=hit; return image; }
    static TMP_Text Text(string name,Transform parent,float x,float y,float w,float h,string value,int size=24,string key=null)
    {
        var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>(); t.font=font;t.fontSize=size;t.color=Ink;
        t.text=value; t.raycastTarget=false; t.alignment=TextAlignmentOptions.Midline; t.textWrappingMode=TextWrappingModes.Normal;
        if(key!=null)
        {
            var l=t.gameObject.AddComponent<LocalizeStringEvent>(); l.StringReference=new LocalizedString("UI",key);
            var setter=(UnityEngine.Events.UnityAction<string>)Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<string>),t,typeof(TMP_Text).GetProperty("text").GetSetMethod());
            UnityEventTools.AddPersistentListener(l.OnUpdateString,setter);
        }
        return t;
    }
    static UnityEngine.UI.Button Button(string name,Transform parent,float x,float y,float w,string key,string text=null)
    {
        var r=Rect(name,parent,x,y,w,52); var image=Image(r,Gold,true); var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=image;
        var colors=b.colors; colors.highlightedColor=new Color(1.2f,1.2f,1.2f,1); colors.pressedColor=new Color(.65f,.65f,.65f,1); colors.disabledColor=new Color(.4f,.4f,.4f,.6f); b.colors=colors;
        Image(Rect("Fill",r,0,0,w-4,48),Panel); Text("Label",r,0,0,w-16,46,text??"",23,key);
        r.gameObject.AddComponent<UiButtonSound>(); return b;
    }
    static TMP_InputField Input(string name,Transform parent,float x,float y,float w,string value,bool numeric)
    {
        var r=Rect(name,parent,x,y,w,52); var bg=Image(r,new Color32(48,49,53,255),true);
        var area=Rect("TextArea",r,0,0,w-20,48); area.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        var text=Text("Text",area,0,0,w-20,48,value,23); text.alignment=TextAlignmentOptions.MidlineLeft;
        var input=r.gameObject.AddComponent<TMP_InputField>(); input.textViewport=area; input.textComponent=(TextMeshProUGUI)text;
        input.targetGraphic=bg; input.contentType=numeric?TMP_InputField.ContentType.IntegerNumber:TMP_InputField.ContentType.Standard;
        input.characterLimit=numeric?3:2048; input.text=value; return input;
    }
    static UnityEngine.UI.Slider Slider(string name,Transform parent,float x,float y)
    {
        var r=Rect(name,parent,x,y,340,36); var bg=Image(r,Color.clear,true);
        Image(Rect("Track",r,0,0,340,4),Gold);
        var area=Rect("HandleArea",r,0,0,328,20); var handle=Image(Rect("Handle",area,0,0,12,0),Ink,true);
        var slider=r.gameObject.AddComponent<UnityEngine.UI.Slider>(); slider.handleRect=handle.rectTransform;slider.targetGraphic=handle;slider.value=.5f;return slider;
    }
    static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
    { var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo(); }
    public static string Build()
    {
        if(EditorApplication.isPlaying) throw new Exception("Stop play first");
        if(EditorSceneManager.GetActiveScene().isDirty) throw new Exception("Save scene first");
        if(EditorSceneManager.GetActiveScene().name!="MainMenu") throw new Exception("Open MainMenu first");
        var canvas=GameObject.Find("MainMenuCanvas"); if(!canvas || canvas.transform.Find("PuzzleCreationOverlay")) throw new Exception("Missing canvas or already built");
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        string[,] entries={
            {"create.open","Из картинки","From image"},{"create.title","СОЗДАТЬ ПАЗЛ","CREATE A PUZZLE"},
            {"create.browse","Выбрать файл","Choose file"},{"create.load","Загрузить","Load"},{"create.start","Начать","Start"},{"create.close","Назад","Back"},
            {"create.width","Ширина","Width"},{"create.height","Высота","Height"},{"create.aspect","Пропорции исходника","Keep image proportions"},
            {"create.cropX","Кадр: влево / вправо","Crop: left / right"},{"create.cropY","Кадр: вниз / вверх","Crop: down / up"},
            {"create.preview","ПРЕДПРОСМОТР","PREVIEW"},{"create.sizes","РАЗМЕР СЕТКИ · 1–128","GRID SIZE · 1–128"},
            {"create.hint","PNG / JPEG · до 20 МБ и 16 млн пикселей. Файл остаётся на устройстве.","PNG / JPEG · up to 20 MB and 16 million pixels. Files stay on this device."},
            {"create.empty","Выберите изображение","Choose an image"},{"create.count","{0} × {1} · {2} пикселей","{0} × {1} · {2} pixels"},
            {"create.error","Не удалось открыть PNG/JPEG. Проверьте файл и его размер.","Cannot open PNG/JPEG. Check the file and its size."},
            {"create.sizeError","Каждая сторона должна быть от 1 до 128.","Each side must be between 1 and 128."},
            {"create.pathHint","На этой платформе вставьте путь к файлу и нажмите «Загрузить».","On this platform, enter a local file path and press Load."}
        };
        foreach(var table in collection.StringTables)
        { for(int i=0;i<entries.GetLength(0);i++)table.AddEntry(entries[i,0],entries[i,table.LocaleIdentifier.Code=="ru"?1:2]);EditorUtility.SetDirty(table); }
        EditorUtility.SetDirty(collection.SharedData);EditorUtility.SetDirty(collection);LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null,collection);
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/UI/InterfaceLatinCyrillic.asset");
        var open=Button("CreatePuzzleButton",canvas.transform,0,-260,300,"create.open");
        // Keep the existing menu's horizontal alignment, place the additional action under Settings.
        var settings=(RectTransform)canvas.transform.Find("SettingsButton"); var or=(RectTransform)open.transform;
        or.anchorMin=settings.anchorMin;or.anchorMax=settings.anchorMax;or.pivot=settings.pivot;
        or.anchoredPosition=settings.anchoredPosition+new Vector2(0,-172); or.sizeDelta=settings.sizeDelta;
        ((RectTransform)open.transform.Find("Fill")).sizeDelta=or.sizeDelta-new Vector2(4,4);
        var openLabel=open.GetComponentInChildren<TMP_Text>();openLabel.fontSize=settings.GetComponentInChildren<TMP_Text>().fontSize;
        openLabel.rectTransform.sizeDelta=or.sizeDelta-new Vector2(24,12);
        var overlay=Rect("PuzzleCreationOverlay",canvas.transform,0,0,0,0); overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
        Image(overlay,new Color(0,0,0,.86f),true);
        var panel=Rect("CreationPanel",overlay,0,0,1120,760);Image(panel,Gold,true);Image(Rect("Fill",panel,0,0,1116,756),Panel);
        Text("Title",panel,0,325,900,60,"",36,"create.title");
        var close=Button("CloseCreation",panel,-415,-320,220,"create.close");var start=Button("StartPuzzle",panel,415,-320,220,"create.start");start.interactable=false;
        start.transform.Find("Fill").GetComponent<UnityEngine.UI.Image>().color=Gold;
        start.transform.Find("Label").GetComponent<TMP_Text>().color=new Color32(24,25,28,255);
        var path=Input("ImagePath",panel,-125,245,780,"",false); var browse=Button("BrowseImage",panel,420,245,220,"create.browse");
        var load=Button("LoadImage",panel,420,180,220,"create.load");
        Text("PreviewLabel",panel,-300,150,420,40,"",22,"create.preview");
        var well=Rect("PreviewWell",panel,-300,-60,400,400); Image(well,new Color32(14,15,17,255));
        var preview=Rect("PuzzlePreview",well,0,0,360,360).gameObject.AddComponent<UnityEngine.UI.RawImage>();preview.raycastTarget=false;preview.color=Color.white;preview.enabled=false;
        var count=Text("PixelCount",panel,-300,-280,460,40,"",24);
        Text("SizeLabel",panel,270,115,480,38,"",22,"create.sizes");
        var presets=new UnityEngine.UI.Button[4]; int[] sizes={10,16,32,64};
        for(int i=0;i<4;i++)presets[i]=Button("Preset"+sizes[i],panel,90+i*120,60,106,null,sizes[i]+"×"+sizes[i]);
        Text("WidthLabel",panel,105,4,150,36,"",21,"create.width");Text("HeightLabel",panel,350,4,150,36,"",21,"create.height");
        var width=Input("PuzzleWidth",panel,105,-44,150,"10",true);var height=Input("PuzzleHeight",panel,350,-44,150,"10",true);
        var tr=Rect("PreserveAspect",panel,250,-98,450,40);var toggle=tr.gameObject.AddComponent<UnityEngine.UI.Toggle>();
        var box=Image(Rect("Box",tr,-205,0,30,30),Gold,true); var check=Image(Rect("Check",box.transform,0,0,18,18),Ink);
        toggle.targetGraphic=box;toggle.graphic=check;toggle.isOn=false;Text("Label",tr,20,0,390,40,"",22,"create.aspect");
        Text("CropXLabel",panel,240,-150,420,32,"",20,"create.cropX");var cropX=Slider("CropX",panel,240,-184);
        Text("CropYLabel",panel,240,-223,420,32,"",20,"create.cropY");var cropY=Slider("CropY",panel,240,-256);
        var status=Text("CreationStatus",panel,-110,182,800,60,"",21);
        var controller=GameObject.Find("MainMenuController").AddComponent<PuzzleCreationView>();
        Set(controller,"overlay",overlay.gameObject);Set(controller,"menu",controller.GetComponent<MainMenuController>());
        Set(controller,"open",open);Set(controller,"close",close);Set(controller,"browse",browse);Set(controller,"load",load);Set(controller,"start",start);
        Set(controller,"path",path);Set(controller,"width",width);Set(controller,"height",height);Set(controller,"preserveAspect",toggle);
        Set(controller,"cropX",cropX);Set(controller,"cropY",cropY);Set(controller,"preview",preview);Set(controller,"status",status);Set(controller,"count",count);
        var so=new SerializedObject(controller);var array=so.FindProperty("presets");array.arraySize=4;
        for(int i=0;i<4;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=presets[i];so.ApplyModifiedPropertiesWithoutUndo();
        overlay.gameObject.SetActive(false);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Puzzle creation UI built and localized";
    }
}
