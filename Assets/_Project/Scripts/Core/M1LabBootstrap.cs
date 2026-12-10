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

        // "-bp-benchmark" is for local frame-time measurement: no menus and no frame cap.
        public static bool Benchmarking => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-bp-benchmark") >= 0;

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
            Application.targetFrameRate = Benchmarking ? -1 : 60;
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
            if (!SuppressMainMenu && !Application.isBatchMode && !Benchmarking)
            {
                new GameObject("Main Menu").AddComponent<MainMenuPresenter>().Initialize(sessions, manager);
                new GameObject("Pause Menu").AddComponent<PauseMenuPresenter>().Initialize(manager, sessions);
            }
            new GameObject("Tutorial").AddComponent<TutorialOverlay>().Initialize(manager);
            if (!Application.isEditor && !Application.isBatchMode)
                new GameObject("Local session diagnostics").AddComponent<LocalSessionDiagnostics>();
            if (Benchmarking) agent.gameObject.AddComponent<BenchmarkTurntable>();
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
            decorMaterials.Clear();
            decorCache.Clear();
            List<Material> finishes = new();
            LaboratoryFurnishing.Reset(finishes);
            GameObject furnishing = new("Laboratory Furnishing");
            furnishing.transform.SetParent(root.transform);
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
                LaboratoryFurnishing.Surface(go, block.Name, block.Size, block.Color);
                if (block.Name.EndsWith("cover island"))
                    foreach (LaboratoryRoomDefinition owner in layout.Rooms)
                        if (block.Name.StartsWith(owner.Name))
                            LaboratoryFurnishing.FinishIsland(furnishing.transform, owner, block.Position, block.Size);
                if (!block.Navigation)
                {
                    NavMeshModifier modifier = go.AddComponent<NavMeshModifier>();
                    modifier.ignoreFromBuild = true;
                }
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            // Dark and tense: the room lights give orientation, the flashlight does the seeing.
            RenderSettings.ambientLight = new Color(.1f,.122f,.15f);
            RenderSettings.reflectionIntensity = .15f;
            foreach (Light sceneLight in Object.FindObjectsByType<Light>())
            {
                if (sceneLight.type != LightType.Directional) continue;
                sceneLight.intensity = .04f;
                sceneLight.shadows = LightShadows.None;
            }
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.012f,.02f,.028f);
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .016f;
            foreach (LaboratoryRoomDefinition room in layout.Rooms)
            {
                CreateLight(root.transform, room.Name + " work light", room.Center + new Vector3(0,4.4f,0), Color.Lerp(Color.white,room.Accent,.3f), 22, 11);
                // A visible fixture under the light so the ceiling reads as built, not as a light source.
                CreateDecorBox(root.transform, room.Name + " lamp housing", room.Center + new Vector3(0,4.15f,0), new Vector3(1.9f,.12f,1.1f), new Color(.08f,.1f,.12f), false);
                CreateDecorBox(root.transform, room.Name + " lamp lens", room.Center + new Vector3(0,4.08f,0), new Vector3(1.7f,.03f,0.95f), Color.Lerp(Color.white,room.Accent,.35f), true);
                DressRoom(root.transform, room, materials);
                LaboratoryFurnishing.FurnishRoom(furnishing.transform, room);
                GameObject sign = new(room.Name, typeof(TextMeshPro));
                sign.transform.SetParent(root.transform);
                sign.transform.position = room.Center + new Vector3(0,3.5f,room.Center.z > 0 ? -11.25f : 11.25f);
                sign.transform.rotation = Quaternion.Euler(0, room.Center.z > 0 ? 0 : 180,0);
                TextMeshPro text = sign.GetComponent<TextMeshPro>();
                text.text = room.Name;
                text.font = TMP_Settings.defaultFontAsset;
                text.fontSize = 1.15f;
                text.alignment = TextAlignmentOptions.Center;
                text.color = Color.Lerp(room.Accent, Color.white, .45f);
                text.rectTransform.sizeDelta = new Vector2(8f, 1.6f);
                CreateDecorBox(sign.transform, room.Name + " sign plate", Vector3.back * .06f,
                    new Vector3(9.2f, 1.5f, .06f), new Color(.05f,.08f,.1f), false, true);
                CreateDecorBox(sign.transform, room.Name + " sign edge", Vector3.back * .04f + Vector3.up * .68f,
                    new Vector3(9.2f, .05f, .04f), room.Accent, true, true);
            }
            foreach (float x in new[] { -40f,-20f,0f,20f,40f })
            {
                CreateLight(root.transform, "Concourse light", new Vector3(x,4.5f,0), new Color(.55f,.75f,1), 15, 6);
                CreateDecorBox(root.transform, "Concourse lamp " + x, new Vector3(x,4.25f,0), new Vector3(1.2f,.1f,.9f), new Color(.08f,.1f,.12f), false);
                CreateDecorBox(root.transform, "Concourse lens " + x, new Vector3(x,4.19f,0), new Vector3(1f,.03f,.75f), new Color(.7f,.85f,1f), true);
            }
            CreateDoorTrim(root.transform, layout);
            List<Material> allMaterials = new(materials.Values);
            allMaterials.AddRange(decorMaterials);
            allMaterials.AddRange(finishes);
            // Hundreds of small static parts: batch them to keep draw calls low.
            StaticBatchingUtility.Combine(furnishing);
            root.AddComponent<GeneratedLabResources>().Materials = allMaterials.ToArray();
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
            // Integrated GPU target: no real-time shadows from the room lights.
            light.shadows = LightShadows.None;
        }

        // Visual-only room dressing. Every piece has no collider, so NavMesh and gameplay roots stay unchanged.
        // BP-09: panelled walls, structural ribs, ceiling beams, conduits and room-specific equipment
        // replace the plain cube surfaces. All parts share a small number of cached materials.
        private static void DressRoom(Transform root, LaboratoryRoomDefinition room, Dictionary<Color, Material> materials)
        {
            Color trim = Color.Lerp(room.Accent, new Color(.72f, .8f, .84f), .6f);
            Color graphite = new Color(.09f, .12f, .14f);
            Color steel = new Color(.19f, .24f, .27f);
            Color panel = Color.Lerp(steel, room.Accent, .12f);
            Color panelDark = Color.Lerp(graphite, room.Accent, .06f);

            CreateDecorBox(root, room.Name + " ceiling panel", room.Center + new Vector3(0, 6.05f, 0), new Vector3(7f, .08f, 2.2f), trim, true);
            CreateDecorBox(root, room.Name + " ceiling cove", room.Center + new Vector3(0, 5.95f, 0), new Vector3(20f, .06f, .14f), trim, true);

            for (int side = -1; side <= 1; side += 2)
            {
                float wallX = room.Center.x + side * 11.84f;
                CreateDecorBox(root, room.Name + " base trim", new Vector3(wallX - side * .04f, .16f, room.Center.z), new Vector3(.16f, .32f, 21.4f), graphite, false);
                CreateDecorBox(root, room.Name + " upper band", new Vector3(wallX - side * .04f, 4.4f, room.Center.z), new Vector3(.08f, .18f, 21.4f), trim, true);
                CreateDecorBox(root, room.Name + " floor accent", new Vector3(room.Center.x + side * 9.4f, .055f, room.Center.z), new Vector3(.24f, .02f, 20f), room.Accent, true);
                // Two rows of recessed wall panels along the long side walls.
                for (int row = 0; row < 2; row++)
                {
                    float y = 1.35f + row * 1.62f;
                    for (int index = 0; index < 4; index++)
                    {
                        float z = room.Center.z - 7.8f + index * 5.2f;
                        CreateDecorBox(root, room.Name + " wall panel", new Vector3(wallX - side * .06f, y, z),
                            new Vector3(.07f, 1.3f, 4.2f), row == 0 ? panel : panelDark, false);
                        CreateDecorBox(root, room.Name + " panel seam", new Vector3(wallX - side * .1f, y + .68f, z),
                            new Vector3(.03f, .04f, 4.2f), trim, true);
                    }
                }
                // Structural ribs break the long flat surfaces.
                for (int index = 0; index < 4; index++)
                {
                    float z = room.Center.z - 8.4f + index * 5.6f;
                    CreateDecorBox(root, room.Name + " wall rib", new Vector3(wallX - side * .16f, 2.5f, z),
                        new Vector3(.34f, 4.7f, .3f), steel, false);
                }
                // Conduit run and drops at the top of the wall.
                CreateDecorBox(root, room.Name + " conduit", new Vector3(wallX - side * .3f, 4.95f, room.Center.z),
                    new Vector3(.16f, .16f, 20.4f), new Color(.3f, .34f, .36f), false);
                for (int index = 0; index < 3; index++)
                {
                    float z = room.Center.z - 6f + index * 6f;
                    CreateDecorBox(root, room.Name + " conduit drop", new Vector3(wallX - side * .3f, 3.4f, z),
                        new Vector3(.12f, 2.9f, .12f), new Color(.28f, .32f, .34f), false);
                }
            }

            // Portal wall cladding either side of the 3 m doorway, on both ends of the room.
            for (int side = -1; side <= 1; side += 2)
            {
                float wallZ = room.Center.z + side * 10.84f;
                CreateDecorBox(root, room.Name + " portal trim", new Vector3(room.Center.x, .16f, wallZ - side * .04f), new Vector3(23f, .3f, .14f), graphite, false);
                for (int half = -1; half <= 1; half += 2)
                {
                    CreateDecorBox(root, room.Name + " portal panel", new Vector3(room.Center.x + half * 6.9f, 1.9f, wallZ - side * .07f),
                        new Vector3(10f, 3.4f, .07f), panelDark, false);
                    CreateDecorBox(root, room.Name + " portal frame", new Vector3(room.Center.x + half * 1.62f, 2.1f, wallZ - side * .12f),
                        new Vector3(.16f, 4.2f, .26f), steel, false);
                }
                CreateDecorBox(root, room.Name + " portal header", new Vector3(room.Center.x, 4.25f, wallZ - side * .12f),
                    new Vector3(3.42f, .2f, .26f), trim, true);
            }

            for (int index = 0; index < 3; index++)
            {
                CreateDecorBox(root, room.Name + " ceiling beam", room.Center + new Vector3(0, 5.7f, -7f + index * 7f),
                    new Vector3(22.6f, .2f, .28f), graphite, false);
            }
            // Floor inlay identifies the room without covering the walkable surface collider.
            CreateDecorBox(root, room.Name + " floor inlay", room.Center + new Vector3(0, .045f, 0), new Vector3(7.2f, .02f, 4.6f), panelDark, false);
            // A thin outline: a solid slab here glared like a light panel and hid the inlay.
            for (int side = -1; side <= 1; side += 2)
            {
                CreateDecorBox(root, room.Name + " inlay edge", room.Center + new Vector3(side * 3.65f, .052f, 0), new Vector3(.08f, .012f, 4.68f), room.Accent, true);
                CreateDecorBox(root, room.Name + " inlay edge", room.Center + new Vector3(0, .052f, side * 2.34f), new Vector3(7.38f, .012f, .08f), room.Accent, true);
            }

            DressRoomIdentity(root, room, graphite, steel, trim);
            CreatePropCluster(root, room.Center + new Vector3(-8.6f, 0f, 8.2f), room.Name + " barrels", "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Props/Prop_Barrel_Large", 3);
            CreatePropCluster(root, room.Center + new Vector3(8.9f, 0f, -8.4f), room.Name + " crates", "SourcePacks/Quaternius/Modular SciFi MegaKit[Standard]/FBX/Props/Prop_Crate3", 2);
        }

        // Room function decides the equipment. Props sit against the walls, away from mission items.
        private static void DressRoomIdentity(Transform root, LaboratoryRoomDefinition room, Color graphite, Color steel, Color trim)
        {
            Vector3 c = room.Center;
            switch (room.Purpose)
            {
                case LaboratoryRoomPurpose.Archive:
                    for (int index = 0; index < 4; index++)
                    {
                        float x = c.x - 8.4f + index * 1.5f;
                        CreateDecorBox(root, room.Name + " server rack", new Vector3(x, 1.05f, c.z - 9.4f), new Vector3(1.2f, 2.1f, .9f), graphite, false);
                        CreateDecorBox(root, room.Name + " rack face", new Vector3(x, 1.05f, c.z - 8.93f), new Vector3(1f, 1.9f, .04f), new Color(.1f, .16f, .19f), false);
                        CreateDecorBox(root, room.Name + " rack leds", new Vector3(x, 1.6f, c.z - 8.9f), new Vector3(.8f, .05f, .03f), new Color(.3f, .9f, 1f), true);
                        CreateDecorBox(root, room.Name + " rack leds low", new Vector3(x, 1.1f, c.z - 8.9f), new Vector3(.8f, .05f, .03f), new Color(.9f, .7f, .2f), true);
                    }
                    break;
                case LaboratoryRoomPurpose.Analysis:
                case LaboratoryRoomPurpose.Bioprocess:
                    for (int index = 0; index < 2; index++)
                    {
                        float x = c.x + (index == 0 ? -7.4f : 7.4f);
                        CreateDecorBox(root, room.Name + " bench top", new Vector3(x, .95f, c.z - 8.2f), new Vector3(4.2f, .1f, 1.3f), steel, false);
                        CreateDecorBox(root, room.Name + " bench leg", new Vector3(x - 1.8f, .48f, c.z - 8.2f), new Vector3(.12f, .95f, 1.1f), graphite, false);
                        CreateDecorBox(root, room.Name + " bench leg", new Vector3(x + 1.8f, .48f, c.z - 8.2f), new Vector3(.12f, .95f, 1.1f), graphite, false);
                        CreateDecorBox(root, room.Name + " bench screen", new Vector3(x, 1.35f, c.z - 8.6f), new Vector3(.9f, .55f, .05f), new Color(.15f, .55f, .62f), true);
                        CreateDecorBox(root, room.Name + " sample rack", new Vector3(x + 1.2f, 1.15f, c.z - 8.2f), new Vector3(.8f, .3f, .5f), trim, false);
                    }
                    for (int index = 0; index < 2; index++)
                    {
                        float x = c.x + (index == 0 ? -8.8f : 8.8f);
                        CreateDecorBox(root, room.Name + " reagent tank", new Vector3(x, 1.1f, c.z + 8.6f), new Vector3(1.1f, 2.2f, 1.1f), new Color(.22f, .26f, .3f), false);
                        CreateDecorBox(root, room.Name + " tank band", new Vector3(x, 1.7f, c.z + 8.6f), new Vector3(1.16f, .12f, 1.16f), trim, true);
                    }
                    break;
                case LaboratoryRoomPurpose.Containment:
                    for (int index = 0; index < 3; index++)
                    {
                        float x = c.x - 5f + index * 5f;
                        CreateDecorBox(root, room.Name + " hazard stripe", new Vector3(x, .1f, c.z + 8.9f), new Vector3(3.4f, .02f, .5f), new Color(.9f, .55f, .12f), true);
                        CreateDecorBox(root, room.Name + " containment post", new Vector3(x, 1.2f, c.z + 9.6f), new Vector3(.18f, 2.4f, .18f), new Color(.85f, .35f, .2f), false);
                    }
                    CreateDecorBox(root, room.Name + " blast shutter", new Vector3(c.x, 3.1f, c.z + 10.6f), new Vector3(6f, 2.4f, .16f), new Color(.16f, .19f, .2f), false);
                    break;
                case LaboratoryRoomPurpose.Intake:
                    CreateDecorBox(root, room.Name + " reception desk", new Vector3(c.x - 7.6f, .55f, c.z - 8.4f), new Vector3(3.6f, 1.1f, 1.1f), steel, false);
                    CreateDecorBox(root, room.Name + " desk screen", new Vector3(c.x - 7.6f, 1.25f, c.z - 8.6f), new Vector3(.7f, .45f, .05f), new Color(.2f, .65f, .75f), true);
                    for (int index = 0; index < 3; index++)
                        CreateDecorBox(root, room.Name + " locker", new Vector3(c.x + 7.8f + index * .62f, .95f, c.z - 9.1f), new Vector3(.6f, 1.9f, .6f), graphite, false);
                    break;
                default: // Dispatch and extraction
                    for (int index = 0; index < 3; index++)
                        CreateDecorBox(root, room.Name + " loading crate", new Vector3(c.x - 8.2f + index * 1.3f, .45f, c.z + 8.4f), new Vector3(1.2f, .9f, 1.2f), new Color(.24f, .28f, .3f), false);
                    CreateDecorBox(root, room.Name + " dispatch rail", new Vector3(c.x, 3.6f, c.z + 9.6f), new Vector3(10f, .16f, .16f), new Color(.6f, .7f, .75f), false);
                    CreateDecorBox(root, room.Name + " dispatch beacon", new Vector3(c.x + 8.6f, 2.4f, c.z - 9.4f), new Vector3(.22f, .3f, .22f), new Color(.3f, .95f, .55f), true);
                    break;
            }
        }

        private static void CreatePropCluster(Transform root, Vector3 origin, string name, string resource, int count)
        {
            for (int index = 0; index < count; index++)
            {
                GameObject holder = new(name + " " + index);
                holder.transform.SetParent(root);
                holder.transform.position = origin + new Vector3(index * .95f, .5f, (index % 2) * .7f);
                holder.transform.localScale = new Vector3(1.1f, 1f, 1.1f);
                Collider collider = holder.GetComponent<Collider>();
                if (collider != null) Object.Destroy(collider);
                if (!RuntimeModelVisual.TryAdd(holder, resource, "Visual", .9f, false)) Object.Destroy(holder);
            }
        }

        private static void CreateDoorTrim(Transform root, LaboratoryLayout layout)
        {
            foreach (LaboratoryItemDefinition item in layout.Items)
            {
                if (item.Kind != LaboratoryItemKind.Door) continue;
                Color accent = new Color(.26f, .55f, .62f);
                CreateDecorBox(root, item.Id + " frame left", item.Position + new Vector3(-1.62f, .55f, 0), new Vector3(.18f, 3.1f, .42f), accent, true);
                CreateDecorBox(root, item.Id + " frame right", item.Position + new Vector3(1.62f, .55f, 0), new Vector3(.18f, 3.1f, .42f), accent, true);
                CreateDecorBox(root, item.Id + " lintel", item.Position + new Vector3(0f, 1.95f, 0), new Vector3(3.42f, .16f, .42f), accent, true);
            }
        }

        private static readonly List<Material> decorMaterials = new();
        private static readonly Dictionary<(Color, bool), Material> decorCache = new();

        private static void CreateDecorBox(Transform parent, string name, Vector3 position, Vector3 size, Color color, bool emissive, bool local = false)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            if (local)
            {
                box.transform.localPosition = position;
                box.transform.localRotation = Quaternion.identity;
                box.transform.localScale = size;
            }
            else
            {
                box.transform.position = position;
                box.transform.localScale = size;
            }
            Collider collider = box.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
            box.GetComponent<Renderer>().sharedMaterial = DecorMaterial(color, emissive);
        }

        private static Material DecorMaterial(Color color, bool emissive)
        {
            if (decorCache.TryGetValue((color, emissive), out Material cached)) return cached;
            Material material = new(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .35f);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * .3f);
            }
            decorCache[(color, emissive)] = material;
            decorMaterials.Add(material);
            return material;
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
