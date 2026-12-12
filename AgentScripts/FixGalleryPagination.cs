using System;
using TMPro;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Localization.Components;

public static class FixGalleryPagination
{
    public static string Run()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.name!="MainMenu" || scene.isDirty)throw new Exception("Requires saved MainMenu in Edit Mode");
        var panel=GameObject.Find("MainMenuCanvas").transform.Find("GalleryOverlay/GalleryPanel");
        Button(panel,"PreviousPage",-100,72,"‹");
        Button(panel,"NextPage",100,72,"›");
        Button(panel,"ResumePersonal",280,240,null);
        Button(panel,"AddImage",550,260,null);
        var page=panel.Find("Page").GetComponent<TMP_Text>();
        page.rectTransform.anchoredPosition=new Vector2(0,-369);page.rectTransform.sizeDelta=new Vector2(96,52);
        page.fontSize=22;page.alignment=TextAlignmentOptions.Midline;page.textWrappingMode=TextWrappingModes.NoWrap;
        page.color=new Color32(234,222,202,255);page.raycastTarget=false;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Centered pagination: arrow / counter / arrow; footer actions separated.";
    }
    static void Button(Transform panel,string name,float x,float width,string glyph)
    {
        var rect=(RectTransform)panel.Find(name);rect.anchoredPosition=new Vector2(x,-369);rect.sizeDelta=new Vector2(width,52);
        ((RectTransform)rect.Find("Fill")).sizeDelta=new Vector2(width-4,48);
        var label=rect.Find("Label").GetComponent<TMP_Text>();label.rectTransform.sizeDelta=new Vector2(width-16,46);
        if(glyph==null)return;
        // Navigation symbols do not change with locale; remove their old text localization binding.
        var localize=label.GetComponent<LocalizeStringEvent>();if(localize)UnityEngine.Object.DestroyImmediate(localize);
        if(!label.font.HasCharacters(glyph))glyph=name=="PreviousPage"?"<":">";
        label.text=glyph;label.fontSize=34;label.alignment=TextAlignmentOptions.Midline;
    }
}
