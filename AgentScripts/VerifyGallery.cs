using System;
using System.IO;
using System.Reflection;
using RGBPixelCanvas.Painting;
using RGBPixelCanvas.UI;
using UnityEngine;
using UnityEngine.UI;

// Run in MainMenu Play Mode. Uses isolated saves; never writes player progress.
public static class VerifyGallery
{
    static T Field<T>(object target, string name) => (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    public static string Run()
    {
        if (!Application.isPlaying) throw new Exception("Requires MainMenu Play Mode");
        var host=GameObject.Find("MainMenuController");
        var gallery=host.GetComponent<GalleryView>();
        var creation=host.GetComponent<PuzzleCreationView>();
        var original=Field<ProgressRepository>(gallery,"repository");
        string directory=Path.Combine(Path.GetTempPath(),"rgb-gallery-ui-"+Guid.NewGuid().ToString("N"));
        var repository=new ProgressRepository(Path.Combine(directory,"progress-v2.json"));
        var repositoryField=typeof(GalleryView).GetField("repository",BindingFlags.Instance|BindingFlags.NonPublic);
        try
        {
            repositoryField.SetValue(gallery,repository);
            var puzzle=Field<GalleryCatalog>(gallery,"catalog").Entries[0].CreatePuzzle();
            var complete=new GameProgress(puzzle);
            for(int i=0;i<complete.channels.Length;i++) complete.channels[i]=puzzle.Target[i];
            repository.Save(complete);
            gallery.OpenCollection();
            var cards=Field<GalleryCardView[]>(gallery,"cards");
            Check(cards.Length==4,"Expected four catalog cards");
            Field<Button>(cards[0],"action").onClick.Invoke();
            Check(Field<GameObject>(gallery,"resultOverlay").activeSelf,"Completed card must show result");
            Field<Button>(gallery,"restart").onClick.Invoke();
            Check(Field<bool>(gallery,"confirmRestart"),"Restart must require confirmation");
            Check(repository.ListSessions().Count==1,"First restart click must not overwrite progress");
            gallery.Close();
            for(byte i=1;i<=5;i++) repository.Save(new GameProgress(new PuzzleDefinition(1,1,new byte[]{i,0,0})));
            gallery.OpenPersonal();
            Check(Field<Button>(gallery,"next").gameObject.activeSelf,"Personal library must paginate");
            Field<Button>(gallery,"next").onClick.Invoke();
            Check(cards[0].gameObject.activeSelf && !cards[1].gameObject.activeSelf,"Second page must contain one card");
            Field<Button>(gallery,"addImage").onClick.Invoke();
            Check(creation.IsOpen,"Import modal must open");
            var group=Field<CanvasGroup>(creation,"underlyingGallery");
            Check(group && !group.interactable,"Import modal must block underlying buttons");
            creation.Close();
            Check(group.interactable,"Closing import must restore gallery interaction");
            gallery.Close();
            return "PASS: completed result, restart confirmation, personal pagination, import modal and focus isolation. Player saves untouched.";
        }
        finally
        {
            if(creation.IsOpen) creation.Close();
            gallery.Close();
            repositoryField.SetValue(gallery,original);
            // Only the unique test-owned directory created by this invocation.
            if(Directory.Exists(directory)) Directory.Delete(directory,true);
        }
    }
}
