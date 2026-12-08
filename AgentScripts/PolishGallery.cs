using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using RGBPixelCanvas.UI;

public static class PolishGallery
{
    public static string Apply()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "MainMenu" || EditorSceneManager.GetActiveScene().isDirty)
            throw new Exception("Requires saved MainMenu in Edit mode");
        var host = GameObject.Find("MainMenuController"); var canvas = GameObject.Find("MainMenuCanvas").transform;
        var view = host.GetComponent<GalleryView>();
        var so = new SerializedObject(view); var buttons = so.FindProperty("menuButtons");buttons.arraySize=5;
        string[] names={"NewGameButton","ContinueButton","SettingsButton","CreatePuzzleButton","QuitButton"};
        for(int i=0;i<names.Length;i++)buttons.GetArrayElementAtIndex(i).objectReferenceValue=canvas.Find(names[i]).GetComponent<UnityEngine.UI.Button>();
        so.ApplyModifiedPropertiesWithoutUndo();
        var menu = new SerializedObject(host.GetComponent<MainMenuController>());
        menu.FindProperty("creation").objectReferenceValue=host.GetComponent<PuzzleCreationView>();menu.ApplyModifiedPropertiesWithoutUndo();
        foreach(string name in new[]{"CollectionTab","PersonalTab"})
        {
            var tab=canvas.Find("GalleryOverlay/GalleryPanel/"+name).GetComponent<UnityEngine.UI.Button>();
            tab.transform.Find("Fill").gameObject.SetActive(false);tab.targetGraphic.color=Color.white;
            var colors=tab.colors;colors.normalColor=new Color32(52,55,61,255);colors.highlightedColor=new Color32(80,76,65,255);
            colors.selectedColor=colors.highlightedColor;colors.disabledColor=new Color32(190,153,95,255);tab.colors=colors;
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Menu focus blocked behind gallery, active tab gold";
    }
    public static string SecondPass()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().name != "MainMenu" || EditorSceneManager.GetActiveScene().isDirty)
            throw new Exception("Requires saved MainMenu in Edit mode");
        var panel=GameObject.Find("MainMenuCanvas").transform.Find("GalleryOverlay/GalleryPanel");
        var group=panel.GetComponent<CanvasGroup>();
        if (!group) group=panel.gameObject.AddComponent<CanvasGroup>();
        var creation=new SerializedObject(GameObject.Find("MainMenuController").GetComponent<PuzzleCreationView>());
        creation.FindProperty("underlyingGallery").objectReferenceValue=group;
        creation.ApplyModifiedPropertiesWithoutUndo();
        // Keep the bottom row readable: more separation between page number and navigation.
        ((RectTransform)panel.Find("Page")).anchoredPosition=new Vector2(-185,-337);
        for(int i=0;i<4;i++)
        {
            panel.Find("Card"+i+"/Dimensions").GetComponent<TMPro.TMP_Text>().fontSize=22;
            panel.Find("Card"+i+"/Progress").GetComponent<TMPro.TMP_Text>().fontSize=22;
        }
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        return "Larger dimensions and state labels; page counter aligned with paging controls";
    }
}
