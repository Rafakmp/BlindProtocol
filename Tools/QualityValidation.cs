using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Compilation;

public static class QualityValidation
{
    public static object InspectRuntime()
    {
        var manager=BlindProtocol.Core.PrototypeGameManager.Instance;
        if(manager==null)return new { ready=false };
        UnityEngine.Canvas.ForceUpdateCanvases();
        return new
        {
            ready=true,
            rooms=manager.Layout.Rooms.Count,
            blocks=manager.Layout.Blocks.Count,
            hacker=manager.HackerView,
            inputBlocked=manager.Agent.InputBlocked,
            camerasRendering=manager.Cameras.Count(camera=>camera.FeedCamera.enabled),
            guards=manager.Guards.Select(guard=>new { guard.DisplayName, guard.State, onNavMesh=guard.Locomotion.Agent.isOnNavMesh }).ToArray(),
            eventSystems=UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length
        };
    }

    public static void ShowHacker()
    {
        var manager=BlindProtocol.Core.PrototypeGameManager.Instance;
        if(manager==null)throw new InvalidOperationException("Enter Play Mode first.");
        if(!manager.HackerView)manager.ToggleHackerView();
    }

    public static object InspectMap()
    {
        var hud=BlindProtocol.Core.PrototypeGameManager.Instance.GetComponent<BlindProtocol.UI.PrototypeHudPresenter>();
        var map=hud.MapGraphic;
        UnityEngine.Canvas.ForceUpdateCanvases();
        var mesh=map.canvasRenderer.GetMesh();
        var result=new { rect=map.rectTransform.rect.ToString(),active=map.isActiveAndEnabled,vertices=mesh==null?0:mesh.vertexCount,cull=map.canvasRenderer.cull,
            labels=map.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(text=>new { text.text,rect=text.rectTransform.rect.ToString() }).ToArray() };
        return result;
    }

    public static void ShowField()
    {
        var manager=BlindProtocol.Core.PrototypeGameManager.Instance;
        if(manager==null)throw new InvalidOperationException("Enter Play Mode first.");
        if(manager.HackerView)manager.ToggleHackerView();
    }

    public static string ImportSources()
    {
        string[] paths = Directory.GetFiles("Assets/_Project", "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles("Assets/_Project", "*.asmdef", SearchOption.AllDirectories)).ToArray();
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in paths)
                AssetDatabase.ImportAsset(path.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
        }
        finally { AssetDatabase.StopAssetEditing(); }
        CompilationPipeline.RequestScriptCompilation();
        return "Imported " + paths.Length + " game source/assembly files; compile requested.";
    }
}
