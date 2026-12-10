using System.Collections.Generic;
using BlindProtocol.Player;
using BlindProtocol.Multiplayer;
using BlindProtocol.UI;
using TMPro;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace BlindProtocol.Core
{
    public static class M1LabBootstrap
    {
        public static float MissionLoadStartedAt { get; private set; }
        public static void MarkMissionRestart() => MissionLoadStartedAt = Time.realtimeSinceStartup;

        // PlayMode tests drive the Agent directly; they keep the boot menu closed.
        public static bool SuppressMainMenu { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoadClock()
        {
            MissionLoadStartedAt = 0f;
            SuppressMainMenu = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        public static void EnsureBuilt()
        {
            if (Object.FindAnyObjectByType<AgentController>() != null) return;
            Application.targetFrameRate = 60;
            foreach (Camera camera in Object.FindObjectsByType<Camera>()) Object.Destroy(camera.gameObject);
            LaboratoryContent content = Resources.Load<LaboratoryContent>("BlindProtocol/Laboratory");
            MissionConfiguration configuration = Resources.Load<MissionConfiguration>("BlindProtocol/Mission");
            LaboratoryLayout layout = content != null ? content.CreateLayout() : LaboratoryLayout.CreateDefault();
            CreateLab(layout);
            AgentController agent = CreateAgent(layout.AgentSpawn);
            PrototypeGameManager manager = new GameObject("Prototype Systems").AddComponent<PrototypeGameManager>();
            manager.Initialize(agent, layout, BuildNavigation, content, configuration);
            MultiplayerSessionController sessions = new GameObject("Multiplayer Systems").AddComponent<MultiplayerSessionController>();
            sessions.Initialize(manager);
            if (!SuppressMainMenu && !Application.isBatchMode)
            {
                new GameObject("Main Menu").AddComponent<MainMenuPresenter>().Initialize(sessions, manager);
                new GameObject("Pause Menu").AddComponent<PauseMenuPresenter>().Initialize(manager, sessions);
            }
            new GameObject("Tutorial").AddComponent<TutorialOverlay>().Initialize(manager);
            if (!Application.isEditor && !Application.isBatchMode)
                new GameObject("Local session diagnostics").AddComponent<LocalSessionDiagnostics>();
            Debug.Log("[Blind Protocol] Six-wing laboratory and navigation initialized.");
        }

        private static void BuildNavigation()
        {
            NavMeshSurface surface = new GameObject("Runtime Navigation").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = .15f;
            surface.BuildNavMesh();
        }

        private static void CreateLab(LaboratoryLayout layout)
        {
            GameObject root = new("Laboratory Geometry");
            Dictionary<Color, Material> materials = new();
            foreach (LaboratoryBlockDefinition block in layout.Blocks)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = block.Name;
                go.transform.SetParent(root.transform);
                go.transform.SetPositionAndRotation(block.Position, block.Rotation);
                go.transform.localScale = block.Size;
                if (!materials.TryGetValue(block.Color, out Material material))
                {
                    Material template = Resources.Load<Material>("BlindProtocol/GreyboxLit");
                    material = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.color = block.Color;
                    material.SetFloat("_Smoothness", .22f);
                    materials.Add(block.Color, material);
                }
                go.GetComponent<Renderer>().sharedMaterial = material;
                if (!block.Navigation)
                {
                    NavMeshModifier modifier = go.AddComponent<NavMeshModifier>();
                    modifier.ignoreFromBuild = true;
                }
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.19f,.23f,.28f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.04f,.065f,.08f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .012f;
            foreach (LaboratoryRoomDefinition room in layout.Rooms)
            {
                foreach (float z in new[] { -5f, 5f })
                    CreateLight(root.transform, room.Name + " work light", room.Center + new Vector3(0,4.2f,z), Color.Lerp(Color.white,room.Accent,.2f), 19, 45);
                GameObject sign = new(room.Name, typeof(TextMeshPro));
                sign.transform.SetParent(root.transform);
                sign.transform.position = room.Center + new Vector3(0,3.5f,room.Center.z > 0 ? -11.25f : 11.25f);
                sign.transform.rotation = Quaternion.Euler(0, room.Center.z > 0 ? 0 : 180,0);
                TextMeshPro text = sign.GetComponent<TextMeshPro>();
                text.text = room.Name;
                text.font = TMP_Settings.defaultFontAsset;
                text.fontSize = 4;
                text.alignment = TextAlignmentOptions.Center;
                text.color = room.Accent;
                text.rectTransform.sizeDelta = new Vector2(10,1);
            }
            foreach (float x in new[] { -40f,-20f,0f,20f,40f })
                CreateLight(root.transform, "Concourse light", new Vector3(x,4.5f,0), new Color(.55f,.75f,1), 17, 35);
            root.AddComponent<GeneratedLabResources>().Materials = new List<Material>(materials.Values).ToArray();
        }

        private static void CreateLight(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
        {
            GameObject lamp = new(name);
            lamp.transform.SetParent(parent);
            lamp.transform.position = position;
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
        }

        private static AgentController CreateAgent(Vector3 spawn)
        {
            GameObject agent = new("Field Agent");
            agent.transform.position = spawn;
            CharacterController controller = agent.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = .35f;
            controller.center = Vector3.up * .9f;
            controller.stepOffset = .3f;
            agent.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            GameObject cameraObject = new("Agent Camera");
            cameraObject.transform.SetParent(agent.transform);
            cameraObject.transform.localPosition = new Vector3(0,1.6f,0);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = .05f;
            camera.fieldOfView = 78;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<Light>();
            cameraObject.AddComponent<AgentFlashlight>();
            return agent.AddComponent<AgentController>();
        }
    }

    public sealed class GeneratedLabResources : MonoBehaviour
    {
        public Material[] Materials;
        private void OnDestroy()
        {
            foreach (Material material in Materials ?? System.Array.Empty<Material>()) if (material != null) Object.Destroy(material);
        }
    }
}
