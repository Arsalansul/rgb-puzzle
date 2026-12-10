using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using RGBPixelCanvas.UI;

public static class PolishHintFeedback
{
    public static string Apply()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(Application.isPlaying||scene.name!="BrushGym"||scene.isDirty)throw new Exception("Requires saved BrushGym");
        var pipette=GameObject.Find("Eyedropper").GetComponent<RectTransform>();pipette.sizeDelta=new Vector2(56,56);
        var status=GameObject.Find("PixelHintStatus").GetComponent<RectTransform>();
        var background=GameObject.Find("HintStatusBackground").GetComponent<RectTransform>();
        status.anchoredPosition=new Vector2(810,-345);status.sizeDelta=new Vector2(256,72);
        background.anchoredPosition=status.anchoredPosition;background.sizeDelta=new Vector2(280,88);
        var view=UnityEngine.Object.FindAnyObjectByType<PixelHintView>();var so=new SerializedObject(view);
        so.FindProperty("statusBackground").objectReferenceValue=background.gameObject;so.ApplyModifiedPropertiesWithoutUndo();
        status.gameObject.SetActive(false);background.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        return "Pipette 56x56; feedback hidden initially; 25px gap below hint button";
    }
}
