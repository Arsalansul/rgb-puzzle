using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Localization;
using TMPro;

public static class SimplifyImageImport
{
    public static string Apply()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.name!="MainMenu" || scene.isDirty)
            throw new Exception("Requires saved MainMenu in Edit Mode");
        var canvas=GameObject.Find("MainMenuCanvas");
        var panel=canvas.transform.Find("PuzzleCreationOverlay/CreationPanel");
        if(!panel || !panel.Find("BrowseImage") || !panel.Find("CreationStatus"))
            throw new Exception("Creation panel is incomplete");
        foreach(string name in new[]{"ImagePath","LoadImage"})
        {
            var old=panel.Find(name);
            if(old) Undo.DestroyObjectImmediate(old.gameObject);
        }
        var browse=(RectTransform)panel.Find("BrowseImage");
        browse.anchoredPosition=new Vector2(0,245);browse.sizeDelta=new Vector2(320,52);
        ((RectTransform)browse.Find("Fill")).sizeDelta=new Vector2(316,48);
        browse.Find("Label").GetComponent<TMP_Text>().rectTransform.sizeDelta=new Vector2(304,46);
        var status=(RectTransform)panel.Find("CreationStatus");
        status.anchoredPosition=new Vector2(0,190);status.sizeDelta=new Vector2(1000,60);
        var collection=LocalizationEditorSettings.GetStringTableCollection("UI");
        foreach(var table in collection.StringTables)
        {
            table.AddEntry("create.pickerUnavailable",table.LocaleIdentifier.Code=="ru"
                ?"Выбор изображения пока недоступен на этой платформе."
                :"Image selection is not yet available on this platform.");
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData);
        AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Removed path and Load controls; centered Choose file and hint";
    }
}
