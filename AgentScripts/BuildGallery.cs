using System;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEditor.Localization;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using RGBPixelCanvas.UI;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.Input;

public static class BuildGallery
{
    static readonly Color Gold = new Color32(190,153,95,255), Panel = new Color32(27,29,33,255), Card = new Color32(39,42,47,255), Ink = new Color32(234,222,202,255);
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
        if(key!=null) Localize(t,key);
        return t;
    }
    static void Localize(TMP_Text t,string key)
    {
        var l=t.GetComponent<LocalizeStringEvent>() ?? t.gameObject.AddComponent<LocalizeStringEvent>(); l.StringReference=new LocalizedString("UI",key);
        if(l.OnUpdateString.GetPersistentEventCount()==0)
        {
            var setter=(UnityEngine.Events.UnityAction<string>)Delegate.CreateDelegate(typeof(UnityEngine.Events.UnityAction<string>),t,typeof(TMP_Text).GetProperty("text").GetSetMethod());
            UnityEventTools.AddPersistentListener(l.OnUpdateString,setter);
        }
    }
    static UnityEngine.UI.Button Button(string name,Transform parent,float x,float y,float w,string key,string text="")
    {
        var r=Rect(name,parent,x,y,w,52); var image=Image(r,Gold,true); var b=r.gameObject.AddComponent<UnityEngine.UI.Button>();b.targetGraphic=image;
        var colors=b.colors; colors.highlightedColor=new Color(1.25f,1.25f,1.25f,1); colors.selectedColor=colors.highlightedColor;
        colors.pressedColor=new Color(.65f,.65f,.65f,1); colors.disabledColor=new Color(.4f,.4f,.4f,.6f); b.colors=colors;
        Image(Rect("Fill",r,0,0,w-4,48),Panel); Text("Label",r,0,0,w-16,46,text,23,key);
        r.gameObject.AddComponent<UiButtonSound>(); return b;
    }
    static void Set(UnityEngine.Object target,string field,UnityEngine.Object value)
    { var s=new SerializedObject(target);s.FindProperty(field).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo(); }
    public static string Build()
    {
        if(EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().isDirty || EditorSceneManager.GetActiveScene().name!="MainMenu")
            throw new Exception("Requires saved MainMenu in Edit mode");
        var canvas=GameObject.Find("MainMenuCanvas"); var host=GameObject.Find("MainMenuController");
        if(!canvas || !host || canvas.transform.Find("GalleryOverlay")) throw new Exception("Missing menu or already built");
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        string[,] entries={
            {"gallery.open","Галерея","Gallery"},{"gallery.title","ГАЛЕРЕЯ","GALLERY"},
            {"gallery.collection","Коллекция","Collection"},{"gallery.personal","Из картинки","From image"},
            {"gallery.add","Добавить картинку","Add image"},{"gallery.collectionHint","Выберите работу. У каждой — свой прогресс.","Choose a picture. Each one keeps its own progress."},
            {"gallery.personalHint","Ваши картинки хранятся на этом устройстве.","Your pictures are stored on this device."},
            {"gallery.empty","Здесь появятся ваши картинки. Добавьте первую!","Your pictures will appear here. Add your first one!"},
            {"gallery.custom","Моя картинка","My picture"},{"gallery.notStarted","Ещё не начато","Not started"},
            {"gallery.progress","Совпало пикселей: {0}%","Pixels matched: {0}%"},{"gallery.complete","Готово","Completed"},
            {"gallery.view","Смотреть","View result"},{"gallery.restart","Начать заново","Restart"},
            {"gallery.confirmRestart","Подтвердить сброс","Confirm restart"},{"gallery.previous","Назад","Previous"},{"gallery.next","Далее","Next"},
            {"gallery.heart","Сердце","Heart"},{"gallery.penguin","Пингвин","Penguin"},
            {"gallery.duck","Утка-джентльмен","Gentleman duck"},{"gallery.reindeer","Оленёнок","Little reindeer"}
        };
        foreach(var table in collection.StringTables)
        { for(int i=0;i<entries.GetLength(0);i++)table.AddEntry(entries[i,0],entries[i,table.LocaleIdentifier.Code=="ru"?1:2]);EditorUtility.SetDirty(table); }
        EditorUtility.SetDirty(collection.SharedData);EditorUtility.SetDirty(collection);LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null,collection);
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Game/Art/UI/InterfaceLatinCyrillic.asset");
        var catalog=ScriptableObject.CreateInstance<GalleryCatalog>();
        var cs=new SerializedObject(catalog);var entriesProp=cs.FindProperty("entries");entriesProp.arraySize=4;
        string[] names={"heart","penguin","duck","reindeer"};
        for(int i=0;i<4;i++)
        {
            var e=entriesProp.GetArrayElementAtIndex(i); e.FindPropertyRelative("titleKey").stringValue="gallery."+names[i];
            e.FindPropertyRelative("target").objectReferenceValue=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Game/Art/Gallery/"+names[i]+".png");
        }
        cs.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(catalog,"Assets/Game/Data/GalleryCatalog.asset");
        var view=host.AddComponent<GalleryView>();var menu=host.GetComponent<MainMenuController>();var creation=host.GetComponent<PuzzleCreationView>();
        var open=canvas.transform.Find("NewGameButton").GetComponent<UnityEngine.UI.Button>();
        var own=canvas.transform.Find("CreatePuzzleButton").GetComponent<UnityEngine.UI.Button>();
        Localize(open.GetComponentInChildren<TMP_Text>(),"gallery.open");
        Set(creation,"open",null);Set(menu,"gallery",view);
        Set(view,"catalog",catalog);Set(view,"menu",menu);Set(view,"creation",creation);Set(view,"input",host.GetComponent<CanvasNavigationInput>());
        Set(view,"openCollection",open);Set(view,"openPersonal",own);
        var overlay=Rect("GalleryOverlay",canvas.transform,0,0,0,0); overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;
        Image(overlay,new Color(0,0,0,.94f),true);
        var panel=Rect("GalleryPanel",overlay,0,0,1460,840);Image(panel,Gold,true);Image(Rect("Fill",panel,0,0,1456,836),Panel);
        Text("Title",panel,0,348,900,60,"",40,"gallery.title");
        var subtitle=Text("Subtitle",panel,0,292,1300,44,"",22);
        var tabA=Button("CollectionTab",panel,-170,224,300,"gallery.collection");var tabB=Button("PersonalTab",panel,170,224,300,"gallery.personal");
        var slots=new GalleryCardView[4];
        for(int i=0;i<4;i++)
        {
            var card=Rect("Card"+i,panel,-525+i*350,-35,326,430);Image(card,Card);
            var title=Text("Title",card,0,178,302,44,"",26);
            Image(Rect("PreviewWell",card,0,15,280,280),Color.black);
            var preview=Rect("Preview",card,0,15,260,260).gameObject.AddComponent<UnityEngine.UI.RawImage>();preview.raycastTarget=false;
            var details=Text("Dimensions",card,0,-141,300,30,"",20);details.color=Gold;
            var progress=Text("Progress",card,0,-177,300,32,"",20);
            var action=Button("Action",panel,-525+i*350,-295,300,null);
            // Button is parented to card so hiding an empty slot hides its action as well.
            action.transform.SetParent(card,true);
            slots[i]=card.gameObject.AddComponent<GalleryCardView>();
            Set(slots[i],"preview",preview);Set(slots[i],"title",title);Set(slots[i],"details",details);Set(slots[i],"progress",progress);
            Set(slots[i],"action",action);Set(slots[i],"actionLabel",action.GetComponentInChildren<TMP_Text>());
        }
        var close=Button("CloseGallery",panel,-585,-369,210,"create.close");
        var add=Button("AddImage",panel,540,-369,280,"gallery.add");var resume=Button("ResumePersonal",panel,240,-369,260,"menu.continue");
        var prev=Button("PreviousPage",panel,-300,-369,200,"gallery.previous");var next=Button("NextPage",panel,-70,-369,200,"gallery.next");
        var page=Text("Page",panel,0,-337,180,28,"",18);
        var status=Text("GalleryStatus",panel,0,165,1360,38,"",21);
        Set(view,"overlay",overlay.gameObject);Set(view,"subtitle",subtitle);Set(view,"status",status);Set(view,"pageLabel",page);
        Set(view,"collectionTab",tabA);Set(view,"personalTab",tabB);Set(view,"close",close);Set(view,"addImage",add);Set(view,"resume",resume);Set(view,"previous",prev);Set(view,"next",next);
        var vs=new SerializedObject(view);var array=vs.FindProperty("cards");array.arraySize=4;
        for(int i=0;i<4;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=slots[i];vs.ApplyModifiedPropertiesWithoutUndo();
        var result=Rect("ResultOverlay",overlay,0,0,1460,840);Image(result,Panel,true);
        var titleResult=Text("ResultTitle",result,0,350,1200,60,"",40);
        var art=Rect("ResultImage",result,0,15,560,560).gameObject.AddComponent<UnityEngine.UI.RawImage>();art.raycastTarget=false;
        var back=Button("BackToGallery",result,-200,-350,320,"create.close");var restart=Button("Restart",result,200,-350,320,null);
        Set(view,"resultOverlay",result.gameObject);Set(view,"resultTitle",titleResult);Set(view,"resultImage",art);
        Set(view,"closeResult",back);Set(view,"restart",restart);Set(view,"restartLabel",restart.GetComponentInChildren<TMP_Text>());
        result.gameObject.SetActive(false);overlay.gameObject.SetActive(false);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Gallery catalog and scene UI built; 4 cards, collection/personal tabs, result view; localized RU/EN";
    }
}
