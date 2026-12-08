using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlindProtocol.Core
{
    public enum LaboratoryItemKind
    {
        Door,
        Computer,
        ChemicalStation,
        Extraction,
        BiometricConsole,
        SecurityCamera
    }

    [Serializable]
    public sealed class LaboratoryItemDefinition
    {
        [field: SerializeField] public string Id { get; private set; }
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public LaboratoryItemKind Kind { get; private set; }
        [field: SerializeField] public Vector3 Position { get; private set; }
        [field: SerializeField] public Vector3 Scale { get; private set; }
        [field: SerializeField] public Quaternion Rotation { get; private set; }
        [field: SerializeField] public bool InitiallyAvailable { get; private set; }

        public LaboratoryItemDefinition(string id, string displayName, LaboratoryItemKind kind, Vector3 position,
            Vector3 scale, Quaternion rotation = default, bool initiallyAvailable = true)
        {
            Id = string.IsNullOrWhiteSpace(id) ? throw new ArgumentException("Layout IDs cannot be empty.", nameof(id)) : id;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? id : displayName;
            Kind = kind;
            Position = position;
            Scale = scale;
            Rotation = rotation == default ? Quaternion.identity : rotation;
            InitiallyAvailable = initiallyAvailable;
        }
    }

    public sealed class LaboratoryLayout
    {
        public Vector2 Minimum { get; }
        public Vector2 Maximum { get; }
        public IReadOnlyList<LaboratoryItemDefinition> Items { get; }
        public IReadOnlyList<LaboratoryRoomDefinition> Rooms { get; }
        public IReadOnlyList<LaboratoryBlockDefinition> Blocks { get; }
        public Vector3 AgentSpawn { get; }

        public LaboratoryLayout(Vector2 minimum, Vector2 maximum, IReadOnlyList<LaboratoryItemDefinition> items,
            IReadOnlyList<LaboratoryRoomDefinition> rooms = null, IReadOnlyList<LaboratoryBlockDefinition> blocks = null,
            Vector3 agentSpawn = default)
        {
            if (maximum.x <= minimum.x || maximum.y <= minimum.y)
            {
                throw new ArgumentException("Layout bounds must have positive area.");
            }

            Minimum = minimum;
            Maximum = maximum;
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Rooms = rooms ?? Array.Empty<LaboratoryRoomDefinition>();
            Blocks = blocks ?? Array.Empty<LaboratoryBlockDefinition>();
            AgentSpawn = agentSpawn;
            HashSet<string> ids = new(StringComparer.Ordinal);
            foreach (LaboratoryItemDefinition item in items)
            {
                if (item == null || !ids.Add(item.Id))
                {
                    throw new ArgumentException("Layout item IDs must be unique.", nameof(items));
                }
            }
        }

        public Vector2 Normalize(Vector3 worldPosition) => new(
            Mathf.InverseLerp(Minimum.x, Maximum.x, worldPosition.x),
            Mathf.InverseLerp(Minimum.y, Maximum.y, worldPosition.z));

        public static LaboratoryLayout CreateDefault()
        {
            Color cyan = new(.15f, .65f, .75f);
            Color amber = new(.9f, .55f, .15f);
            Color violet = new(.6f, .4f, .85f);
            LaboratoryRoomDefinition[] rooms =
            {
                new("01 // INTAKE", new Vector3(-32,0,-18), cyan,LaboratoryRoomPurpose.Intake),
                new("02 // DATA ARCHIVE", new Vector3(0,0,-18), cyan,LaboratoryRoomPurpose.Archive),
                new("03 // DISPATCH", new Vector3(32,0,-18), amber,LaboratoryRoomPurpose.Dispatch),
                new("04 // ANALYSIS", new Vector3(-32,0,18), violet,LaboratoryRoomPurpose.Analysis),
                new("05 // BIOPROCESS", new Vector3(0,0,18), violet,LaboratoryRoomPurpose.Bioprocess),
                new("06 // HIGH CONTAINMENT", new Vector3(32,0,18), amber,LaboratoryRoomPurpose.Containment)
            };
            List<LaboratoryBlockDefinition> blocks = new();
            Color wall = new(.2f, .25f, .29f);
            void Block(string name, Vector3 position, Vector3 size, Color color, bool map = true, bool navigation = true, Quaternion rotation = default)
                => blocks.Add(new LaboratoryBlockDefinition(name, position, size, color, map, navigation, rotation));
            Block("Facility floor", new Vector3(0,-.25f,0), new Vector3(96,.5f,72), new Color(.075f,.1f,.12f), false);
            Block("Facility ceiling", new Vector3(0,6.2f,0), new Vector3(96,.25f,72), new Color(.08f,.1f,.12f), false, false);
            Block("North perimeter", new Vector3(0,3,36), new Vector3(96,6,.4f), wall);
            Block("South perimeter", new Vector3(0,3,-36), new Vector3(96,6,.4f), wall);
            Block("East perimeter", new Vector3(48,3,0), new Vector3(.4f,6,72), wall);
            Block("West perimeter", new Vector3(-48,3,0), new Vector3(.4f,6,72), wall);
            foreach (LaboratoryRoomDefinition room in rooms)
            {
                Vector3 center = room.Center;
                Block(room.Name + " floor", center + Vector3.up * .015f, new Vector3(23.5f,.03f,21.5f), Color.Lerp(room.Accent, new Color(.1f,.13f,.15f), .8f), false, false);
                foreach (int side in new[] { -1, 1 })
                {
                    // Two aligned 3m doorways per room provide a loop instead of dead-end corridors.
                    foreach (int half in new[] { -1, 1 })
                        Block(room.Name + " portal wall", center + new Vector3(half * 6.75f,2.5f,side * 11), new Vector3(10.5f,5,.35f), wall);
                    Block(room.Name + " portal header", center + new Vector3(0,4.2f,side * 11), new Vector3(3,1.6f,.35f), wall);
                    Block(room.Name + " side wall", center + new Vector3(side * 12,2.5f,0), new Vector3(.35f,5,22), wall);
                    Vector3 furniture = room.Purpose switch
                    {
                        LaboratoryRoomPurpose.Archive => new Vector3(2,2.5f,8),
                        LaboratoryRoomPurpose.Analysis => new Vector3(3,1.1f,5),
                        LaboratoryRoomPurpose.Bioprocess => new Vector3(3,1.6f,4),
                        LaboratoryRoomPurpose.Containment => new Vector3(2,2,5),
                        LaboratoryRoomPurpose.Intake => new Vector3(1.5f,2,4),
                        _ => new Vector3(3,1.8f,6)
                    };
                    Block(room.Name + " cover island", center + new Vector3(side * 7, furniture.y*.5f,0), furniture, new Color(.14f,.2f,.23f));
                    Block(room.Name + " aisle marker", center + new Vector3(side * 1.8f,.035f,0), new Vector3(.12f,.025f,21), room.Accent, false, false);
                }
            }
            Block("Observation deck", new Vector3(0,2.85f,-32), new Vector3(16,.3f,6), wall);
            float rampAngle = -Mathf.Atan2(3,12) * Mathf.Rad2Deg;
            Block("Observation access ramp", new Vector3(14,1.35f,-32), new Vector3(Mathf.Sqrt(153),.3f,3), wall, false, true, Quaternion.Euler(0,0,rampAngle));
            Block("Observation north rail", new Vector3(0,3.55f,-35), new Vector3(16,1.1f,.15f), amber);
            Block("Observation west rail", new Vector3(-8,3.55f,-32), new Vector3(.15f,1.1f,6), amber);
            Block("Observation south rail", new Vector3(0,3.55f,-29), new Vector3(16,1.1f,.15f), amber);
            LaboratoryItemDefinition Item(string id, string name, LaboratoryItemKind kind, float x, float z, bool available = true)
                => new(id,name,kind,new Vector3(x,.75f,z),new Vector3(1.4f,1.5f,1.4f), initiallyAvailable: available);
            LaboratoryItemDefinition Door(string id, string name, float x, float z)
                => new(id,name,LaboratoryItemKind.Door,new Vector3(x,1.65f,z),new Vector3(3,3.3f,.3f));
            return new LaboratoryLayout(new Vector2(-48,-36),new Vector2(48,36),new[]
            {
                Door("door-start","Intake airlock",-32,-7), Door("door-lab","Bioprocess airlock",0,7), Door("door-security","Containment airlock",32,7),
                Item("pc-alpha","Intake terminal",LaboratoryItemKind.Computer,-36,-18),
                Item("pc-beta","Archive terminal",LaboratoryItemKind.Computer,-4,-18),
                Item("pc-gamma","Containment terminal",LaboratoryItemKind.Computer,28,18),
                Item("chemical-a","Analysis reagent",LaboratoryItemKind.ChemicalStation,-36,22),
                Item("chemical-b","Bioprocess reagent",LaboratoryItemKind.ChemicalStation,-4,22),
                Item("chemical-special","Maximum-purity reagent",LaboratoryItemKind.ChemicalStation,36,22,false),
                Item("extraction","Dispatch extraction",LaboratoryItemKind.Extraction,36,-22),
                Item("console-left","Biometric console A",LaboratoryItemKind.BiometricConsole,28,12),
                Item("console-right","Biometric console B",LaboratoryItemKind.BiometricConsole,36,12),
                new LaboratoryItemDefinition("camera-a","Analysis camera",LaboratoryItemKind.SecurityCamera,new Vector3(-32,4,8),Vector3.one*.35f,Quaternion.Euler(18,0,0)),
                new LaboratoryItemDefinition("camera-b","Bioprocess camera",LaboratoryItemKind.SecurityCamera,new Vector3(0,4,8),Vector3.one*.35f,Quaternion.Euler(18,0,0)),
                new LaboratoryItemDefinition("camera-c","Dispatch camera",LaboratoryItemKind.SecurityCamera,new Vector3(32,4,-8),Vector3.one*.35f,Quaternion.Euler(18,180,0))
            }, rooms, blocks, new Vector3(-38,.05f,-24));
        }
    }

    public enum LaboratoryRoomPurpose { Intake, Archive, Dispatch, Analysis, Bioprocess, Containment }
    [Serializable]
    public sealed class LaboratoryRoomDefinition
    {
        [field: SerializeField] public string Name { get; private set; }
        [field: SerializeField] public Vector3 Center { get; private set; }
        [field: SerializeField] public Color Accent { get; private set; }
        [field: SerializeField] public LaboratoryRoomPurpose Purpose { get; private set; }
        public LaboratoryRoomDefinition(string name, Vector3 center, Color accent,LaboratoryRoomPurpose purpose) { Name = name; Center = center; Accent = accent; Purpose=purpose; }
    }

    [Serializable]
    public sealed class LaboratoryBlockDefinition
    {
        [field: SerializeField] public string Name { get; private set; }
        [field: SerializeField] public Vector3 Position { get; private set; }
        [field: SerializeField] public Vector3 Size { get; private set; }
        [field: SerializeField] public Color Color { get; private set; }
        [field: SerializeField] public bool DrawOnMap { get; private set; }
        [field: SerializeField] public bool Navigation { get; private set; }
        [field: SerializeField] public Quaternion Rotation { get; private set; }
        public LaboratoryBlockDefinition(string name, Vector3 position, Vector3 size, Color color, bool drawOnMap, bool navigation, Quaternion rotation)
        { Name=name; Position=position; Size=size; Color=color; DrawOnMap=drawOnMap; Navigation=navigation; Rotation=rotation==default?Quaternion.identity:rotation; }
    }
}
