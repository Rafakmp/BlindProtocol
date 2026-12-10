using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BlindProtocol.Core
{
    // Visual-only furniture and surface finishes. Nothing here has a collider, so
    // navigation, sight lines, interaction rays and mission objects are unaffected.
    public static class LaboratoryFurnishing
    {
        private enum Finish { Paint, Metal, Gloss, Glow }

        private static readonly Dictionary<(Color, Finish), Material> cache = new();
        private static readonly Dictionary<(string, Color), Material> surfaces = new();
        private static List<Material> owned;
        private static Mesh cube, cylinder, sphere;

        private static readonly Color White = new(.62f, .66f, .68f);
        private static readonly Color Steel = new(.42f, .46f, .5f);
        private static readonly Color Graphite = new(.1f, .13f, .15f);
        private static readonly Color Black = new(.025f, .03f, .035f);
        private static readonly Color Yellow = new(.75f, .55f, .08f);
        private static readonly Color Red = new(.6f, .12f, .09f);
        private static readonly Color Green = new(.12f, .34f, .14f);
        private static readonly Color Teal = new(.12f, .55f, .62f);
        private static readonly Color Violet = new(.42f, .26f, .7f);
        private static readonly Color Amber = new(.8f, .46f, .08f);
        private static readonly Color Paper = new(.7f, .68f, .6f);
        private static readonly Color Blue = new(.14f, .24f, .34f);

        public static void Reset(List<Material> materials)
        {
            owned = materials;
            cache.Clear();
            surfaces.Clear();
            cube = Primitive(PrimitiveType.Cube);
            cylinder = Primitive(PrimitiveType.Cylinder);
            sphere = Primitive(PrimitiveType.Sphere);
        }

        private static Mesh Primitive(PrimitiveType type)
        {
            GameObject temporary = GameObject.CreatePrimitive(type);
            Mesh mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temporary);
            return mesh;
        }

        // Textures the structural blocks. UVs are in metres, so nothing stretches.
        public static void Surface(GameObject block, string name, Vector3 size, Color color)
        {
            string finish; float tile, brightness;
            if (name == "Facility floor") { finish = "LabFloorPlate"; tile = 2.4f; brightness = 3f; }
            else if (name.EndsWith(" floor")) { finish = "LabFloorTile"; tile = 4.8f; brightness = 1.15f; }
            else if (name.EndsWith("cover island")) { finish = "LabMetal"; tile = 2f; brightness = 1.9f; }
            else if (name.Contains("wall") || name.Contains("perimeter") || name.Contains("header") || name.Contains("ceiling") || name.Contains("deck"))
            { finish = "LabWall"; tile = 3.5f; brightness = 1.35f; }
            else return;

            if (!surfaces.TryGetValue((finish, color), out Material material))
            {
                Material template = Resources.Load<Material>("BlindProtocol/Materials/" + finish);
                if (template == null) return;
                material = new Material(template) { color = new Color(color.r * brightness, color.g * brightness, color.b * brightness) };
                surfaces.Add((finish, color), material);
                owned.Add(material);
            }
            block.GetComponent<Renderer>().sharedMaterial = material;

            Mesh mesh = Object.Instantiate(cube);
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            Vector2[] uv = new Vector2[vertices.Length];
            for (int index = 0; index < vertices.Length; index++)
            {
                Vector3 p = Vector3.Scale(vertices[index], size), n = normals[index];
                uv[index] = (Mathf.Abs(n.y) > .5f ? new Vector2(p.x, p.z)
                    : Mathf.Abs(n.x) > .5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) / tile;
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
            block.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private static Material Shade(Color color, Finish finish)
        {
            if (cache.TryGetValue((color, finish), out Material material)) return material;
            string source = finish == Finish.Metal ? "LabMetal" : finish == Finish.Glow ? "LabEmissive" : null;
            Material template = source == null ? null : Resources.Load<Material>("BlindProtocol/Materials/" + source);
            material = template != null ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.color = finish == Finish.Metal ? color * 1.5f : color;
            if (finish == Finish.Paint) material.SetFloat("_Smoothness", .24f);
            if (finish == Finish.Gloss) material.SetFloat("_Smoothness", .75f);
            if (finish == Finish.Glow) material.SetColor("_EmissionColor", color * .45f);
            material.enableInstancing = true;
            cache.Add((color, finish), material);
            owned.Add(material);
            return material;
        }

        private static void Part(Transform parent, Mesh mesh, Vector3 position, Vector3 scale, Color color, Finish finish, Vector3 euler = default)
        {
            GameObject part = new("Prop", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Shade(color, finish);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void Box(Transform t, float x, float y, float z, float w, float h, float d, Color color, Finish finish = Finish.Paint) =>
            Part(t, cube, new Vector3(x, y, z), new Vector3(w, h, d), color, finish);

        private static void Tube(Transform t, float x, float y, float z, float diameter, float height, Color color, Finish finish = Finish.Metal, Vector3 euler = default) =>
            Part(t, cylinder, new Vector3(x, y, z), new Vector3(diameter, height * .5f, diameter), color, finish, euler);

        private static void Ball(Transform t, float x, float y, float z, float diameter, Color color, Finish finish = Finish.Paint) =>
            Part(t, sphere, new Vector3(x, y, z), Vector3.one * diameter, color, finish);

        private static Transform Unit(Transform parent, string name, Vector3 position, float yaw)
        {
            Transform unit = new GameObject(name).transform;
            unit.SetParent(parent, false);
            unit.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return unit;
        }

        // ---- Props. Local space: +z faces the room, z = 0 is the back, y = 0 the floor. ----

        private static void Microscope(Transform t, float x, float y, float z)
        {
            Box(t, x, y + .03f, z, .22f, .06f, .3f, White);
            Box(t, x, y + .22f, z - .1f, .08f, .34f, .07f, White);
            Box(t, x, y + .17f, z + .02f, .18f, .025f, .16f, Black);
            Tube(t, x, y + .36f, z - .02f, .07f, .22f, Graphite, Finish.Metal, new Vector3(30f, 0f, 0f));
            Tube(t, x, y + .23f, z + .03f, .035f, .07f, Steel);
        }

        private static void Glassware(Transform t, float x, float y, float z)
        {
            Tube(t, x, y + .1f, z, .13f, .2f, Teal, Finish.Gloss);
            Tube(t, x + .18f, y + .07f, z + .08f, .11f, .14f, Violet, Finish.Gloss);
            Ball(t, x + .36f, y + .08f, z, .16f, Amber, Finish.Gloss);
            Tube(t, x + .36f, y + .2f, z, .045f, .12f, White, Finish.Gloss);
            Box(t, x + .65f, y + .04f, z, .34f, .08f, .12f, Steel, Finish.Metal);
            for (int index = 0; index < 5; index++)
                Tube(t, x + .52f + index * .065f, y + .14f, z, .035f, .2f, index % 2 == 0 ? Teal : White, Finish.Gloss);
        }

        private static void Monitor(Transform t, float x, float y, float z, Color screen)
        {
            Box(t, x, y + .02f, z, .22f, .03f, .18f, Black);
            Box(t, x, y + .14f, z - .03f, .05f, .24f, .04f, Black);
            Box(t, x, y + .36f, z, .62f, .38f, .04f, Black, Finish.Gloss);
            Box(t, x, y + .36f, z + .025f, .56f, .32f, .006f, screen * .45f, Finish.Glow);
            for (int line = 0; line < 4; line++)
                Box(t, x - .1f + line % 2 * .05f, y + .46f - line * .065f, z + .031f, .28f - line * .03f, .014f, .004f, screen, Finish.Glow);
        }

        private static void Chair(Transform t, float x, float z)
        {
            Tube(t, x, .04f, z, .56f, .05f, Black);
            Tube(t, x, .27f, z, .07f, .42f, Steel);
            Box(t, x, .5f, z, .5f, .09f, .48f, Graphite);
            Box(t, x, .87f, z + .23f, .46f, .56f, .07f, Graphite);
        }

        private static void Worktop(Transform t, float width, Color body)
        {
            Box(t, 0f, .92f, .42f, width, .07f, .82f, White, Finish.Gloss);
            Box(t, 0f, .08f, .36f, width - .1f, .16f, .6f, Black);
            int doors = Mathf.Max(2, Mathf.RoundToInt(width / .7f));
            float each = (width - .08f) / doors;
            for (int index = 0; index < doors; index++)
            {
                float x = -width * .5f + .04f + each * (index + .5f);
                Box(t, x, .52f, .42f, each - .03f, .72f, .7f, body);
                Box(t, x, .78f, .785f, each * .45f, .025f, .02f, Steel, Finish.Metal);
            }
        }

        private static void Workbench(Transform t)
        {
            Worktop(t, 3.2f, White);
            Microscope(t, -1.15f, .955f, .45f);
            Microscope(t, -.6f, .955f, .4f);
            Glassware(t, .1f, .955f, .5f);
            Monitor(t, 1.15f, .955f, .22f, Teal);
            Box(t, 0f, 1.75f, .17f, 3.2f, .05f, .34f, Steel, Finish.Metal);
            for (int index = 0; index < 9; index++)
                Tube(t, -1.35f + index * .33f, 1.9f, .17f, .17f, .24f, index % 3 == 0 ? Amber : White, Finish.Gloss);
        }

        private static void GlassCabinet(Transform t, float x)
        {
            Box(t, x, 1.1f, .04f, 1.3f, 2.2f, .06f, Graphite);
            Box(t, x - .64f, 1.1f, .27f, .05f, 2.2f, .5f, Steel, Finish.Metal);
            Box(t, x + .64f, 1.1f, .27f, .05f, 2.2f, .5f, Steel, Finish.Metal);
            Box(t, x, 2.22f, .27f, 1.33f, .08f, .52f, White);
            Box(t, x, .3f, .27f, 1.3f, .6f, .5f, White);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = .62f + shelf * .4f;
                Box(t, x, y, .27f, 1.25f, .025f, .46f, White, Finish.Gloss);
                for (int index = 0; index < 5; index++)
                    Tube(t, x - .46f + index * .23f, y + .12f, .27f, .1f + (index + shelf) % 3 * .02f, .2f,
                        (index + shelf) % 4 == 0 ? Amber : (index + shelf) % 3 == 0 ? Teal : White, Finish.Gloss);
            }
            Box(t, x, 1.4f, .53f, .035f, 1.6f, .025f, Steel, Finish.Metal);
        }

        private static void Fridge(Transform t, float x, Color status)
        {
            Box(t, x, 1.08f, .38f, 1f, 2.16f, .74f, White, Finish.Gloss);
            Box(t, x, 1.24f, .76f, .86f, 1.5f, .02f, Black, Finish.Gloss);
            for (int shelf = 0; shelf < 4; shelf++) Box(t, x, .7f + shelf * .36f, .775f, .8f, .018f, .006f, Steel, Finish.Metal);
            Box(t, x + .39f, 1.2f, .8f, .035f, .8f, .05f, Steel, Finish.Metal);
            Box(t, x - .22f, 2.06f, .76f, .32f, .1f, .01f, status, Finish.Glow);
            for (int vent = 0; vent < 3; vent++) Box(t, x, .12f + vent * .09f, .76f, .8f, .03f, .01f, Black);
        }

        private static void HazardSign(Transform t, float x, float y, float z)
        {
            Part(t, cube, new Vector3(x, y, z), new Vector3(.34f, .34f, .02f), Yellow, Finish.Paint, new Vector3(0f, 0f, 45f));
            Box(t, x, y + .04f, z + .015f, .045f, .17f, .008f, Black);
            Box(t, x, y - .1f, z + .015f, .045f, .045f, .008f, Black);
        }

        private static void ChemicalCabinet(Transform t, float x)
        {
            Box(t, x, .95f, .3f, 1.25f, 1.9f, .58f, Yellow);
            Box(t, x, .95f, .595f, .02f, 1.8f, .008f, Black);
            Box(t, x - .07f, 1.05f, .61f, .03f, .24f, .03f, Steel, Finish.Metal);
            Box(t, x + .07f, 1.05f, .61f, .03f, .24f, .03f, Steel, Finish.Metal);
            Box(t, x, .12f, .6f, 1.25f, .09f, .008f, Black);
            HazardSign(t, x - .32f, 1.5f, .6f);
            Tube(t, x - .3f, 2.07f, .3f, .24f, .34f, Red, Finish.Gloss);
            Tube(t, x + .2f, 2.03f, .3f, .3f, .26f, White, Finish.Gloss);
        }

        private static void Shelving(Transform t)
        {
            const float Width = 3.4f;
            for (int side = -1; side <= 1; side++)
                Box(t, side * Width * .5f, 1.15f, .34f, .07f, 2.3f, .6f, Steel, Finish.Metal);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = .18f + shelf * .66f;
                Box(t, 0f, y, .34f, Width, .05f, .62f, Steel, Finish.Metal);
                if (shelf == 3) break;
                for (int index = 0; index < 4; index++)
                {
                    float x = -Width * .5f + (index + .5f) * Width / 4f;
                    float height = .28f + (index * 2 + shelf) % 3 * .07f;
                    Color color = (index + shelf) % 3 == 0 ? Graphite : (index + shelf) % 3 == 1 ? Paper : Blue;
                    Box(t, x, y + .03f + height * .5f, .34f, Width / 4f - .14f, height, .46f, color);
                    Box(t, x, y + .03f + height * .6f, .575f, .2f, .09f, .006f, White);
                }
            }
        }

        private static void Desk(Transform t, float x, Color screen)
        {
            Box(t, x, .76f, .46f, 1.7f, .05f, .8f, White, Finish.Gloss);
            Box(t, x - .8f, .38f, .46f, .05f, .74f, .72f, Graphite);
            Box(t, x + .62f, .38f, .46f, .38f, .74f, .72f, Graphite);
            Monitor(t, x - .33f, .785f, .28f, screen);
            Monitor(t, x + .36f, .785f, .28f, screen);
            Box(t, x - .2f, .8f, .64f, .5f, .025f, .18f, Black);
            Box(t, x + .22f, .8f, .65f, .08f, .03f, .12f, Black);
            Tube(t, x + .7f, .84f, .55f, .09f, .11f, Red, Finish.Gloss);
            Chair(t, x - .15f, 1.12f);
        }

        private static void ServerRacks(Transform t)
        {
            for (int rack = 0; rack < 4; rack++)
            {
                float x = -1.55f + rack * 1.03f;
                Box(t, x, 1.18f, .4f, .96f, 2.36f, .76f, Black, Finish.Gloss);
                for (int row = 0; row < 11; row++)
                {
                    float y = .24f + row * .19f;
                    Box(t, x, y, .785f, .82f, .13f, .012f, Graphite, Finish.Metal);
                    for (int led = 0; led < 2; led++)
                        Box(t, x - .3f + led * .08f, y, .795f, .028f, .028f, .004f, (row + led + rack) % 5 == 0 ? Amber : Teal, Finish.Glow);
                    Box(t, x + .2f, y, .795f, .26f, .014f, .004f, Black);
                }
            }
        }

        private static void Sink(Transform t)
        {
            Worktop(t, 2.2f, Steel);
            Box(t, -.45f, .96f, .46f, .7f, .015f, .46f, Black, Finish.Gloss);
            Tube(t, -.45f, 1.14f, .17f, .05f, .38f, Steel);
            Tube(t, -.45f, 1.32f, .28f, .045f, .24f, Steel, Finish.Metal, new Vector3(90f, 0f, 0f));
            Glassware(t, .15f, .955f, .5f);
            Box(t, -.45f, 1.85f, .08f, .5f, .62f, .14f, White, Finish.Gloss);
            Box(t, -.45f, 1.68f, .16f, .3f, .09f, .02f, Green, Finish.Glow);
        }

        private static void Cart(Transform t, float x, float z)
        {
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Box(t, x + sx * .36f, .5f, z + sz * .22f, .035f, .86f, .035f, Steel, Finish.Metal);
                    Ball(t, x + sx * .36f, .06f, z + sz * .22f, .11f, Black);
                }
            Box(t, x, .92f, z, .82f, .04f, .52f, Steel, Finish.Metal);
            Box(t, x, .42f, z, .82f, .04f, .52f, Steel, Finish.Metal);
            Box(t, x - .17f, 1.05f, z, .3f, .22f, .3f, Graphite);
            Box(t, x - .17f, 1.09f, z + .155f, .2f, .08f, .008f, Teal, Finish.Glow);
            Tube(t, x + .22f, 1.04f, z, .13f, .2f, Teal, Finish.Gloss);
            Box(t, x, .55f, z, .5f, .22f, .36f, Paper);
        }

        private static void Lockers(Transform t)
        {
            for (int index = 0; index < 5; index++)
            {
                float x = -1.3f + index * .65f;
                Box(t, x, 1.05f, .29f, .61f, 2.1f, .56f, Steel, Finish.Metal);
                for (int vent = 0; vent < 3; vent++) Box(t, x, 1.82f - vent * .08f, .575f, .34f, .025f, .008f, Black);
                Box(t, x + .2f, 1.1f, .59f, .035f, .16f, .03f, Black);
                Box(t, x, 1.45f, .575f, .2f, .09f, .008f, White);
            }
        }

        private static void Plant(Transform t, float x, float z)
        {
            Tube(t, x, .24f, z, .46f, .48f, White, Finish.Gloss);
            Tube(t, x, .485f, z, .4f, .03f, Black, Finish.Paint);
            for (int index = 0; index < 11; index++)
            {
                Quaternion turn = Quaternion.Euler(16f + index % 4 * 9f, index * 137.5f, 0f);
                float length = .5f + index % 3 * .14f;
                Vector3 centre = new Vector3(x, .5f, z) + turn * Vector3.up * (length * .5f);
                Part(t, sphere, centre, new Vector3(.13f, length, .035f), index % 3 == 0 ? new Color(.2f, .46f, .2f) : Green, Finish.Paint, turn.eulerAngles);
            }
        }

        private static void Seating(Transform t)
        {
            Color fabric = new(.1f, .27f, .33f);
            for (int index = 0; index < 3; index++)
            {
                float x = -.72f + index * .72f;
                Box(t, x, .46f, .38f, .66f, .12f, .56f, fabric);
                Box(t, x, .82f, .13f, .66f, .52f, .1f, fabric);
            }
            Box(t, 0f, .35f, .38f, 2.2f, .07f, .1f, Steel, Finish.Metal);
            Box(t, -.9f, .17f, .38f, .07f, .34f, .46f, Steel, Finish.Metal);
            Box(t, .9f, .17f, .38f, .07f, .34f, .46f, Steel, Finish.Metal);
            Plant(t, 1.5f, .35f);
        }

        private static void Tanks(Transform t)
        {
            for (int index = -1; index <= 1; index += 2)
            {
                float x = index * .75f;
                Tube(t, x, 1.15f, .55f, .98f, 1.9f, Steel);
                Part(t, sphere, new Vector3(x, 2.1f, .55f), new Vector3(.98f, .42f, .98f), Steel, Finish.Metal);
                Tube(t, x, .12f, .55f, .8f, .24f, Black);
                Box(t, x, 1.25f, 1.045f, .09f, .9f, .02f, Violet, Finish.Glow);
                Tube(t, x, 1.65f, .55f, 1.02f, .07f, White);
                Tube(t, x, 2.55f, .55f, .13f, .6f, Steel);
            }
            Tube(t, 0f, 2.82f, .55f, .13f, 1.6f, Steel, Finish.Metal, new Vector3(0f, 0f, 90f));
            Ball(t, 0f, 2.82f, .55f, .24f, Red, Finish.Gloss);
        }

        private static void GasBank(Transform t)
        {
            for (int index = 0; index < 5; index++)
            {
                float x = -.9f + index * .45f;
                Color color = index % 2 == 0 ? new Color(.16f, .3f, .46f) : White;
                Tube(t, x, .78f, .28f, .34f, 1.5f, color, Finish.Gloss);
                Ball(t, x, 1.53f, .28f, .34f, color, Finish.Gloss);
                Tube(t, x, 1.76f, .28f, .09f, .14f, Steel);
            }
            Box(t, 0f, 1.05f, .47f, 2.4f, .06f, .03f, Black);
            Box(t, 0f, .5f, .47f, 2.4f, .06f, .03f, Black);
            HazardSign(t, 1.35f, 1.7f, .06f);
        }

        // Mounted above head height, clear of the furniture below.
        private static void WallScreen(Transform t, Color accent)
        {
            Box(t, 0f, 2.95f, .06f, 2.1f, 1.05f, .09f, Black, Finish.Gloss);
            Box(t, 0f, 2.95f, .11f, 1.98f, .93f, .008f, new Color(.015f, .07f, .09f), Finish.Glow);
            for (int bar = 0; bar < 7; bar++)
            {
                float height = .12f + bar * 5 % 7 * .06f;
                Box(t, -.8f + bar * .14f, 2.6f + height * .5f, .118f, .08f, height, .004f, accent * .8f, Finish.Glow);
            }
            for (int line = 0; line < 5; line++)
                Box(t, .55f, 3.28f - line * .14f, .118f, .6f - line % 2 * .18f, .025f, .004f, line == 0 ? accent : Steel, Finish.Glow);
        }

        private static void NoticeBoard(Transform t)
        {
            Box(t, 0f, 2.85f, .04f, 1.7f, 1f, .05f, Steel, Finish.Metal);
            Box(t, 0f, 2.85f, .07f, 1.58f, .88f, .01f, Graphite);
            for (int index = 0; index < 6; index++)
            {
                float x = -.55f + index % 3 * .55f, y = 3.05f - index / 3 * .4f;
                Box(t, x, y, .082f, .38f, .3f, .004f, index == 1 ? Yellow : Paper);
                for (int line = 0; line < 3; line++) Box(t, x - .03f, y + .06f - line * .065f, .087f, .26f, .014f, .003f, Graphite);
            }
        }

        private static Action<Transform>[] Plan(LaboratoryRoomPurpose purpose, Color accent)
        {
            void Screen(Transform t) => WallScreen(t, accent);
            void Fridges(Transform t, Color status) { Fridge(t, -1.1f, status); Fridge(t, 0f, status); Fridge(t, 1.1f, status); }
            void Cabinets(Transform t) { GlassCabinet(t, -.7f); GlassCabinet(t, .7f); }
            void Chemicals(Transform t) { ChemicalCabinet(t, -1.4f); ChemicalCabinet(t, 0f); ChemicalCabinet(t, 1.4f); }

            return purpose switch
            {
                LaboratoryRoomPurpose.Intake => new Action<Transform>[]
                {
                    t => { Seating(t); NoticeBoard(t); }, t => { Desk(t, -.9f, Teal); Desk(t, .9f, Teal); Screen(t); }, t => { Lockers(t); HazardSign(t, 0f, 2.7f, .06f); },
                    t => { Lockers(t); NoticeBoard(t); }, t => { Seating(t); Screen(t); }, t => { Plant(t, -1.3f, .4f); Desk(t, .3f, Teal); NoticeBoard(t); }
                },
                LaboratoryRoomPurpose.Archive => new Action<Transform>[]
                {
                    ServerRacks, t => { Desk(t, -.9f, Teal); Desk(t, .9f, Green); Screen(t); }, ServerRacks,
                    Shelving, ServerRacks, Shelving
                },
                LaboratoryRoomPurpose.Analysis => new Action<Transform>[]
                {
                    Workbench, t => { Cabinets(t); Screen(t); }, t => { Fridge(t, -1.1f, Teal); Fridge(t, 0f, Teal); Cart(t, 1.35f, .45f); },
                    t => { Sink(t); NoticeBoard(t); }, Workbench, t => { Cabinets(t); HazardSign(t, 0f, 2.8f, .06f); }
                },
                LaboratoryRoomPurpose.Bioprocess => new Action<Transform>[]
                {
                    Tanks, t => { Fridges(t, Violet); Screen(t); }, Workbench,
                    t => { Chemicals(t); NoticeBoard(t); }, Tanks, t => { Sink(t); HazardSign(t, .9f, 2.7f, .06f); }
                },
                LaboratoryRoomPurpose.Containment => new Action<Transform>[]
                {
                    GasBank, t => { Chemicals(t); Screen(t); }, t => { Fridges(t, Amber); HazardSign(t, 0f, 2.75f, .06f); },
                    t => { Sink(t); HazardSign(t, .8f, 2.7f, .06f); }, GasBank, t => { Cabinets(t); HazardSign(t, 0f, 2.8f, .06f); }
                },
                _ => new Action<Transform>[]
                {
                    Shelving, t => { Desk(t, -.7f, Amber); Cart(t, 1.2f, .5f); Screen(t); }, Shelving,
                    t => { Cart(t, -1f, .45f); Cart(t, .1f, .5f); Plant(t, 1.4f, .4f); NoticeBoard(t); }, Shelving, t => { Lockers(t); Screen(t); }
                }
            };
        }

        public static void FurnishRoom(Transform root, LaboratoryRoomDefinition room)
        {
            // Six wall bays per room: three each side, between the structural ribs.
            Action<Transform>[] plan = Plan(room.Purpose, room.Accent);
            for (int index = 0; index < plan.Length; index++)
            {
                int side = index < 3 ? -1 : 1;
                Vector3 position = new(room.Center.x + side * 11.42f, 0f, room.Center.z + (index % 3 - 1) * 5.6f);
                plan[index](Unit(root, room.Name + " bay", position, side < 0 ? 90f : -90f));
            }

            // Ceiling ducts, vents, cable trays and hazard chevrons at the doorways.
            Transform services = Unit(root, room.Name + " services", room.Center, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                Tube(services, side * 6f, 5.45f, 0f, .5f, 21.4f, Steel, Finish.Metal, new Vector3(90f, 0f, 0f));
                Box(services, side * 3.4f, 5.6f, 0f, .35f, .08f, 21.4f, Black);
                for (int index = -1; index <= 1; index++)
                {
                    Tube(services, side * 6f, 5.45f, index * 6.5f, .58f, .16f, Graphite, Finish.Metal, new Vector3(90f, 0f, 0f));
                    Box(services, side * 6f, 5.17f, index * 6.5f + 2f, .7f, .06f, .7f, Graphite, Finish.Metal);
                    for (int slat = -2; slat <= 2; slat++) Box(services, side * 6f, 5.13f, index * 6.5f + 2f + slat * .12f, .62f, .02f, .05f, Black);
                }
                for (int stripe = 0; stripe < 9; stripe++)
                    Part(services, cube, new Vector3(-1.6f + stripe * .4f, .048f, side * 9.9f), new Vector3(.18f, .006f, .62f),
                        stripe % 2 == 0 ? Yellow : Black, Finish.Paint, new Vector3(0f, 35f, 0f));
            }
        }

        // Finishes for the cover islands, which keep their original size and collider.
        public static void FinishIsland(Transform root, LaboratoryRoomDefinition room, Vector3 centre, Vector3 size)
        {
            Transform t = Unit(root, room.Name + " island finish", new Vector3(centre.x, 0f, centre.z), 0f);
            float halfX = size.x * .5f, halfZ = size.z * .5f, h = size.y;
            Box(t, 0f, h + .025f, 0f, size.x + .08f, .05f, size.z + .08f, White, Finish.Gloss);
            Box(t, 0f, .08f, 0f, size.x + .05f, .16f, size.z + .05f, Black);
            int columns = Mathf.Max(2, Mathf.RoundToInt(size.z / 1.2f));
            float each = size.z / columns;
            for (int side = -1; side <= 1; side += 2)
                for (int column = 0; column < columns; column++)
                {
                    float z = -halfZ + each * (column + .5f);
                    float x = side * (halfX + .012f);
                    Box(t, x, h * .52f, z - each * .5f, .02f, h - .2f, .03f, Black);
                    Box(t, x, h - .22f, z, .035f, .035f, each * .4f, Steel, Finish.Metal);
                    if (room.Purpose == LaboratoryRoomPurpose.Archive)
                        for (int row = 0; row < 7; row++)
                        {
                            Box(t, x, .35f + row * .27f, z, .012f, .16f, each - .18f, Black, Finish.Gloss);
                            Box(t, side * (halfX + .022f), .35f + row * .27f, z - each * .28f, .006f, .025f, .1f, (row + column) % 4 == 0 ? Amber : Teal, Finish.Glow);
                        }
                    else if (room.Purpose is LaboratoryRoomPurpose.Containment or LaboratoryRoomPurpose.Dispatch)
                        Box(t, x, .5f, z, .012f, .14f, each - .1f, column % 2 == 0 ? Yellow : Black);
                    else
                        for (int vent = 0; vent < 3; vent++) Box(t, x, .34f + vent * .1f, z, .012f, .035f, each * .5f, Black);
                }

            switch (room.Purpose)
            {
                case LaboratoryRoomPurpose.Analysis:
                    Microscope(t, 0f, h + .05f, -1.4f);
                    Glassware(t, -.7f, h + .05f, 0f);
                    Monitor(t, 0f, h + .05f, 1.3f, Teal);
                    break;
                case LaboratoryRoomPurpose.Bioprocess:
                    for (int index = -1; index <= 1; index += 2)
                    {
                        Tube(t, 0f, h + .34f, index * .9f, .8f, .6f, Steel);
                        Part(t, sphere, new Vector3(0f, h + .64f, index * .9f), new Vector3(.8f, .3f, .8f), Violet, Finish.Gloss);
                    }
                    break;
                case LaboratoryRoomPurpose.Dispatch:
                    Box(t, -.4f, h + .3f, -1.5f, 1.2f, .5f, 1.1f, Paper);
                    Box(t, .3f, h + .24f, .3f, 1f, .38f, 1.4f, Blue);
                    Box(t, -.2f, h + .2f, 1.9f, .9f, .3f, .9f, Graphite);
                    break;
                case LaboratoryRoomPurpose.Containment:
                    for (int index = -1; index <= 1; index++) HazardSign(t, 0f, h + .3f, index * 1.4f);
                    break;
            }
        }
    }
}
