using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.UI;
using RGBPixelCanvas.Input;
using RGBPixelCanvas.Canvas;

public static class VerifyEyedropper
{
    static readonly string Folder="Temp/EyedropperVerification";
    static T Field<T>(object target,string name)=>(T)target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static async Task<string> Start()
    {
        Check(Application.isPlaying && SceneManager.GetActiveScene().name=="MainMenu","Requires MainMenu Play mode");
        Check(!File.Exists(Path.Combine(Folder,"session.txt")),"Previous verification needs cleanup");
        Directory.CreateDirectory(Folder);
        foreach(string name in new[]{"progress-v2.json","progress-v2.json.bak"})
        {
            string source=Path.Combine(Application.persistentDataPath,name), backup=Path.Combine(Folder,name);
            if(File.Exists(backup))File.Delete(backup);
            if(File.Exists(source))File.Copy(source,backup);
        }
        var catalog=UnityEditor.AssetDatabase.LoadAssetAtPath<GalleryCatalog>("Assets/Game/Data/GalleryCatalog.asset");
        var progress=new GameProgress(catalog.Entries[0].CreatePuzzle());
        File.WriteAllText(Path.Combine(Folder,"session.txt"),progress.SessionId);
        UnityEngine.Object.FindAnyObjectByType<MainMenuController>().Launch(progress);
        for(int i=0;i<100 && SceneManager.GetActiveScene().name!="BrushGym";i++)await Task.Delay(50);
        await Task.Delay(100);
        return "Isolated session started; Continue pointer backed up";
    }
    public static string Verify()
    {
        var controller=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();
        var progress=Field<GameProgress>(controller,"progress");var model=Field<RgbCanvasModel>(controller,"model");
        var commands=Field<LocalPaintProcessor>(controller,"processor");var tool=Field<EyedropperTool>(controller,"eyedropper");
        var view=UnityEngine.Object.FindAnyObjectByType<EyedropperView>();var input=Field<CanvasPointerInput>(controller,"pointerInput");
        UnityEngine.Canvas.ForceUpdateCanvases();var rect=(RectTransform)input.transform;
        var screen=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        input.UpdateScreenPosition(screen);
        int x=Mathf.Clamp((int)(input.Position.x*model.Width),0,model.Width-1),y=Mathf.Clamp((int)(input.Position.y*model.Height),0,model.Height-1);
        commands.Execute(new PaintStrokeCommand(x,y,x,y,new MixedColor(73,24,51)));
        Field<UnityEngine.UI.Button>(view,"sampleButton").onClick.Invoke();Check(tool.IsPicking,"I button did not arm picker");
        var data=new PointerEventData(EventSystem.current){pointerId=-1,position=screen,button=PointerEventData.InputButton.Left};
        input.OnPointerDown(data);input.OnPointerUp(data);
        Check(!tool.IsPicking && progress.Palette.Enabled && progress.Palette.Active.R==73 && progress.Palette.Active.G==24 && progress.Palette.Active.B==51,"Sampling failed");
        Check(model.GetChannel(x,y,PaintChannel.Blue)==51,"Sampling painted");
        commands.Execute(new PaintStrokeCommand(x,y,x,y,default(MixedColor)));
        input.OnPointerDown(data);input.OnPointerUp(data);Check(model.GetChannel(x,y,PaintChannel.Red)==73,"Saved color paint failed");
        data.button=PointerEventData.InputButton.Right;input.OnPointerDown(data);input.OnPointerUp(data);Check(model.GetChannel(x,y,PaintChannel.Red)==0,"Erase failed");
        var channels=Field<BrushPaletteView>(controller,"paletteView");Field<UnityEngine.UI.Button>(channels,"redButton").onClick.Invoke();
        data.button=PointerEventData.InputButton.Left;input.OnPointerDown(data);input.OnPointerUp(data);Check(model.GetChannel(x,y,PaintChannel.Red)==1,"RGB +1 failed");
        Field<UnityEngine.UI.Button>(view,"colorButton").onClick.Invoke();Check(progress.Palette.Enabled,"C button failed");
        tool.Toggle();var preview=UnityEngine.Object.FindAnyObjectByType<ReferencePreviewController>();preview.SetPreview(true);
        input.OnPointerDown(data);input.OnPointerUp(data);Check(tool.IsPicking && progress.Palette.Active.R==73,"TAB allowed sampling");preview.SetPreview(false);
        input.SetModalBlocked(true);input.OnPointerDown(data);Check(tool.IsPicking,"Modal allowed sampling");input.SetModalBlocked(false);
        tool.Cancel();Check(controller.SaveProgress(),"Save failed");
        Check(ProgressRepository.Local.TryLoadSession(progress.SessionId,out var saved) && saved.Palette.Active.R==73,"Saved color lost");
        var asset=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/Game/Data/CanvasNavigation.inputactions");
        Check(asset.FindAction("Canvas/Eyedropper",true).bindings[0].path=="<Keyboard>/i","I binding missing");
        Check(asset.FindAction("Canvas/SelectSavedColor",true).bindings[0].path=="<Keyboard>/c","C binding missing");
        return "PASS: sample without painting, exact RGB, C selection, paint/erase, RGB +1, TAB/modal block, save roundtrip, I/C bindings";
    }
    public static string Cleanup()
    {
        Check(!Application.isPlaying,"Stop Play mode first");
        string marker=Path.Combine(Folder,"session.txt");if(!File.Exists(marker))return "No test session";
        string id=File.ReadAllText(marker);Check(Guid.TryParseExact(id,"N",out _),"Invalid test ID");
        foreach(string suffix in new[]{".rgb",".rgb.bak"})
        {string file=Path.Combine(Application.persistentDataPath,"sessions",id+suffix);if(File.Exists(file))File.Delete(file);}
        foreach(string name in new[]{"progress-v2.json","progress-v2.json.bak"})
        {string target=Path.Combine(Application.persistentDataPath,name),backup=Path.Combine(Folder,name);if(File.Exists(backup))File.Copy(backup,target,true);else if(File.Exists(target))File.Delete(target);}
        File.Delete(marker);return "Test session removed; original Continue restored";
    }
    public static async Task<string> Keyboard()
    {
        var controller=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();
        var progress=Field<GameProgress>(controller,"progress");var tool=Field<EyedropperTool>(controller,"eyedropper");
        var keyboard=UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
        try
        {
            UnityEditor.EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();
            await Task.Delay(150);
            Check(Application.isFocused,"Game view must be focused for keyboard verification");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.I));
            await Task.Delay(150);Check(tool.IsPicking,"I key failed");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());await Task.Delay(100);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
            await Task.Delay(150);Check(!tool.IsPicking,"Escape key failed");
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState());await Task.Delay(100);
            progress.Palette.SetEnabled(false);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(keyboard,new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.C));
            await Task.Delay(150);Check(progress.Palette.Enabled,"C key failed");
            return "PASS: actual Input System I, Escape and C actions";
        }
        finally { UnityEngine.InputSystem.InputSystem.RemoveDevice(keyboard); }
    }
    public static string Selection()
    {
        string[] names={"RedChannel","GreenChannel","BlueChannelSelected","SavedColor","Eyedropper"};
        for(int i=0;i<names.Length;i++)
        {
            GameObject.Find(names[i]).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            for(int j=0;j<names.Length;j++)
                Check(GameObject.Find(names[j]+"Selection").GetComponent<UnityEngine.UI.Image>().enabled==(i==j),"Selection marker mismatch: "+names[i]+" / "+names[j]);
        }
        var hint=GameObject.Find("EyedropperHint").GetComponent<TMPro.TMP_Text>();hint.ForceMeshUpdate();
        Check(hint.textInfo.lineCount==3 && !hint.isTextOverflowing,"Hint wrapped or overflowed");
        return "PASS: exactly one marker in all five tool states; three hint lines without overflow";
    }
    public static async Task<string> CursorCheck()
    {
        var host=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();
        var cursor=host.GetComponent<EyedropperCursor>();var tool=Field<EyedropperTool>(host,"eyedropper");
        var surface=Field<CanvasPointerInput>(host,"pointerInput");var rect=(RectTransform)surface.transform;
        UnityEngine.Canvas.ForceUpdateCanvases();var center=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        tool.Cancel();cursor.UpdatePointer(center,true);Check(cursor.IsBrushShowing,"Missing brush cursor");
        tool.Toggle();cursor.UpdatePointer(center,true);Check(cursor.IsShowing,"Missing cursor on canvas");
        cursor.UpdatePointer(new Vector2(-50,-50),true);Check(!cursor.IsShowing&&tool.IsPicking,"Leaving canvas canceled tool or kept cursor");
        cursor.UpdatePointer(center,true);Check(cursor.IsShowing,"Reentry failed");
        surface.SetPreviewBlocked(true);cursor.UpdatePointer(center,true);Check(!cursor.IsShowing,"Preview cursor");surface.SetPreviewBlocked(false);
        surface.SetModalBlocked(true);cursor.UpdatePointer(center,true);Check(!cursor.IsShowing,"Modal cursor");surface.SetModalBlocked(false);
        surface.SetNavigationBlocked(true);cursor.UpdatePointer(center,true);Check(!cursor.IsShowing,"Pan cursor");surface.SetNavigationBlocked(false);
        cursor.UpdatePointer(center,false);Check(!cursor.IsShowing,"Unavailable pointer cursor");
        var overlay=new GameObject("CursorTestOverlay",typeof(RectTransform),typeof(UnityEngine.UI.Image));
        try
        {
            overlay.transform.SetParent(rect.parent,false);var cover=(RectTransform)overlay.transform;
            cover.anchorMin=Vector2.zero;cover.anchorMax=Vector2.one;cover.offsetMin=cover.offsetMax=Vector2.zero;UnityEngine.Canvas.ForceUpdateCanvases();
            await Task.Delay(100); // Let the new Graphic enter the canvas raycast/depth registry.
            cursor.UpdatePointer(center,true);Check(!cursor.IsShowing,"UI overlay cursor");
        }
        finally {UnityEngine.Object.DestroyImmediate(overlay);}
        cursor.UpdatePointer(center,true);Check(cursor.IsShowing,"Cursor did not return after overlay");
        tool.Capture(Field<RgbCanvasModel>(host,"model"),0,0);Check(!cursor.IsShowing,"Cursor stayed after capture");
        tool.Toggle();cursor.UpdatePointer(center,true);cursor.enabled=false;Check(!cursor.IsShowing,"Disable did not reset cursor");cursor.enabled=true;tool.Cancel();
        return "PASS: cursor enter/leave/reenter, inactive, TAB/modal/pan, UI occlusion, unavailable pointer, capture and disable";
    }
}
