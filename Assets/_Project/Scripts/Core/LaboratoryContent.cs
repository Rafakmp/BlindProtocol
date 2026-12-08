using System;
using System.Linq;
using UnityEngine;

namespace BlindProtocol.Core
{
    [CreateAssetMenu(menuName = "Blind Protocol/Laboratory Content")]
    public sealed class LaboratoryContent : ScriptableObject
    {
        [SerializeField] private Vector2 minimum, maximum;
        [SerializeField] private Vector3 spawn;
        [SerializeField] private LaboratoryRoomDefinition[] rooms;
        [SerializeField] private LaboratoryBlockDefinition[] blocks;
        [SerializeField] private LaboratoryItemDefinition[] items;
        [SerializeField] private GuardRoute[] guards;

        public GuardRoute[] Guards => guards;

        public LaboratoryLayout CreateLayout()
        {
            if (!Finite(spawn) || !Finite(new Vector3(minimum.x, minimum.y, maximum.x)) || !Finite(new Vector3(maximum.y, 0, 0)))
                throw new InvalidOperationException("Non-finite laboratory bounds or spawn.");
            if (rooms == null || rooms.Length == 0 || blocks == null || blocks.Length == 0 || items == null)
                throw new InvalidOperationException("Laboratory content needs rooms, geometry and fixtures.");
            foreach (LaboratoryBlockDefinition block in blocks)
                if (block == null || !Positive(block.Size) || !Finite(block.Position)) throw new InvalidOperationException("Invalid laboratory block geometry.");
            foreach (LaboratoryItemDefinition item in items)
                if (item == null || !Positive(item.Scale) || !Finite(item.Position)) throw new InvalidOperationException("Invalid laboratory fixture geometry.");
            LaboratoryLayout layout = new(minimum, maximum, items.ToArray(), rooms.ToArray(), blocks.ToArray(), spawn);
            foreach (var required in new[]
            {
                ("pc-alpha", LaboratoryItemKind.Computer), ("pc-beta", LaboratoryItemKind.Computer), ("pc-gamma", LaboratoryItemKind.Computer),
                ("chemical-a", LaboratoryItemKind.ChemicalStation), ("chemical-b", LaboratoryItemKind.ChemicalStation), ("chemical-special", LaboratoryItemKind.ChemicalStation),
                ("extraction", LaboratoryItemKind.Extraction), ("console-left", LaboratoryItemKind.BiometricConsole), ("console-right", LaboratoryItemKind.BiometricConsole)
            })
                if (!items.Any(item => item.Id == required.Item1 && item.Kind == required.Item2))
                    throw new InvalidOperationException("Required mission fixture missing or wrong type: " + required.Item1);
            if (!items.Any(item => item.Kind == LaboratoryItemKind.SecurityCamera)) throw new InvalidOperationException("At least one security camera is required.");
            if (guards == null || guards.Length != 4 || guards.Any(guard => guard == null)
                || guards.Select(guard => guard.id).Distinct().Count() != 4 || guards.Select(guard => guard.role).Distinct().Count() != 4)
                throw new InvalidOperationException("Laboratory content needs four distinct guard routes.");
            foreach (GuardRoute guard in guards)
                if (string.IsNullOrWhiteSpace(guard.id) || guard.waypoints == null || guard.waypoints.Length < 2 || guard.waypoints.Any(point => !Finite(point)))
                    throw new InvalidOperationException("Guard routes need IDs and at least two waypoints.");
            return layout;
        }

        private static bool Positive(Vector3 value) => value.x > 0 && value.y > 0 && value.z > 0
            && !float.IsInfinity(value.sqrMagnitude) && !float.IsNaN(value.sqrMagnitude);
        private static bool Finite(Vector3 value) => !float.IsNaN(value.sqrMagnitude) && !float.IsInfinity(value.sqrMagnitude);

        public void InitializeDefault()
        {
            LaboratoryLayout layout = LaboratoryLayout.CreateDefault();
            minimum = layout.Minimum; maximum = layout.Maximum; spawn = layout.AgentSpawn;
            rooms = layout.Rooms.ToArray(); blocks = layout.Blocks.ToArray(); items = layout.Items.ToArray();
            guards = new[]
            {
                new GuardRoute("guard-chaser", "Chaser", GuardRole.Chaser, Color.red, new Vector3(-42,0,0),new Vector3(-16,0,0),new Vector3(-16,0,32),new Vector3(-42,0,32)),
                new GuardRoute("guard-ambusher", "Ambusher", GuardRole.Ambusher, new Color(1f,.4f,0f), new Vector3(-10,0,12),new Vector3(10,0,12),new Vector3(10,0,24),new Vector3(-10,0,24)),
                new GuardRoute("guard-flanker", "Flanker", GuardRole.Flanker, Color.magenta, new Vector3(16,0,0),new Vector3(44,0,0),new Vector3(44,0,-32),new Vector3(24,0,-32)),
                new GuardRoute("guard-specialist", "Patrol Specialist", GuardRole.PatrolSpecialist, Color.cyan, new Vector3(16,0,0),new Vector3(44,0,0),new Vector3(44,0,32),new Vector3(16,0,32))
            };
        }
    }

    [Serializable]
    public sealed class GuardRoute
    {
        public string id, displayName;
        public GuardRole role;
        public Color color;
        public Vector3[] waypoints;
        public GuardRoute(string id, string name, GuardRole role, Color color, params Vector3[] waypoints)
        { this.id=id; displayName=name; this.role=role; this.color=color; this.waypoints=waypoints; }
    }
}
