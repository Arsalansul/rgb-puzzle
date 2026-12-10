using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.UI;
using RGBPixelCanvas.Input;

public static class VerifyHints
{
    static T Field<T>(object target,string name)=>(T)target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static async Task<string> Verify()
    {
        var host=UnityEngine.Object.FindAnyObjectByType<BrushGymController>();
        var p=Field<GameProgress>(host,"progress");var model=Field<RgbCanvasModel>(host,"model");var c=Field<LocalPaintProcessor>(host,"processor");
        var view=UnityEngine.Object.FindAnyObjectByType<PixelHintView>();var button=Field<UnityEngine.UI.Button>(view,"button");
        var surface=Field<CanvasPointerInput>(host,"pointerInput");var texture=Field<CanvasTextureView>(host,"canvasView");
        Check(!Field<TMPro.TMP_Text>(view,"status").gameObject.activeSelf,"Feedback visible before spending");
        int pixel=-1;for(int i=0;i<model.Width*model.Height;i++){if(p.Puzzle.Target[i*3]==0&&p.Puzzle.Target[i*3+1]==0&&p.Puzzle.Target[i*3+2]==0){pixel=i;break;}}
        Check(pixel>=0,"Need black reference pixel");int x=pixel%model.Width,y=pixel/model.Width;
        c.Execute(new PaintStrokeCommand(x,y,x,y,new MixedColor(0,0,3)));
        surface.SetModalBlocked(true);button.onClick.Invoke();Check(p.Hints.Remaining==3,"Modal spent hint");surface.SetModalBlocked(false);
        texture.ShowReference(true);button.onClick.Invoke();Check(p.Hints.Remaining==3,"TAB spent hint");texture.ShowReference(false);
        button.onClick.Invoke();Check(p.Hints.Remaining==2&&p.Hints.ActivePixel==pixel,"Find failed");
        button.onClick.Invoke();Check(p.Hints.Remaining==2,"Repeat spent hint");
        await Task.Delay(150);
        Check(Field<TMPro.TMP_Text>(view,"status").gameObject.activeSelf,"Feedback missing after spending");
        Check(Field<RectTransform>(view,"marker").gameObject.activeSelf,"Marker hidden");
        Check(ProgressRepository.Local.TryLoadSession(p.SessionId,out var saved)&&saved.Hints.Remaining==2&&saved.Hints.ActivePixel==pixel,"Immediate persistence failed");
        c.Execute(new PaintStrokeCommand(x,y,x,y,default(MixedColor)));await Task.Delay(100);Check(p.Hints.ActivePixel==-1&&!Field<RectTransform>(view,"marker").gameObject.activeSelf,"Correction did not clear marker");
        Check(!Field<TMPro.TMP_Text>(view,"status").gameObject.activeSelf,"Feedback remains after correction");
        // A visible isolated screenshot fixture: restore the artwork, then introduce one tiny error.
        for(int row=0;row<model.Height;row++)for(int col=0;col<model.Width;col++)
        {int i=(row*model.Width+col)*3;c.Execute(new PaintStrokeCommand(col,row,col,row,new MixedColor(p.Puzzle.Target[i],p.Puzzle.Target[i+1],p.Puzzle.Target[i+2])));}
        c.Execute(new PaintStrokeCommand(x,y,x,y,new MixedColor(0,0,3)));button.onClick.Invoke();await Task.Delay(150);
        UnityEngine.Canvas.ForceUpdateCanvases();
        var counter=Field<TMPro.TMP_Text>(view,"counter");counter.ForceMeshUpdate();Check(!counter.isTextOverflowing,"Counter overflow");
        return "PASS modal/TAB blocking, request/repeat, immediate save, correction clears marker; screenshot fixture ready; GameView="+UnityEditor.Handles.GetMainGameViewSize();
    }
}
