using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace WipeUp
{
    public sealed partial class WindowPrototype : MonoBehaviour
    {
        private const string UnlitShader = "Universal Render Pipeline/Unlit";
        private const float HeadHeight = 1.62f;
        private const float WalkSpeed = 2.6f;

        [SerializeField] private Shader surfaceShader = null;
        [SerializeField] private Shader windowShader = null;
        [SerializeField, Min(.1f)] private float cleaningReach = 1.2f;

        private readonly Dictionary<Collider, WindowGlass> windows = new();
        private readonly Dictionary<Collider, MeshCollider> windowFrames = new();
        private readonly List<Material> sceneryMaterials = new();
        private CharacterController player;
        private Camera eyes;
        private readonly Transform[] tools = new Transform[4];
        private readonly int[] toolRotationSteps = new int[4];
        private CleaningTool selectedTool;
        private bool UsingSprayer => selectedTool is CleaningTool.Foam or CleaningTool.Polish;
        private float ToolAngle => -45f * toolRotationSteps[(int)selectedTool];
        private WindowGlass aimedWindow;
        private WindowGlass strokeWindow;
        private Vector2 previousUv;
        private bool withinReach;
        private float yaw;
        private float pitch;

#if UNITY_EDITOR
        private int? previousEditorFrameRate;
#endif

        private void Start()
        {
#if UNITY_EDITOR
            previousEditorFrameRate = Application.targetFrameRate;
            Application.targetFrameRate = previousEditorFrameRate.Value > 0
                ? Mathf.Min(previousEditorFrameRate.Value, 60) : 60;
#endif
            Shader shader = surfaceShader != null ? surfaceShader : Shader.Find(UnlitShader);
            originalAmbientMode = RenderSettings.ambientMode;
            originalAmbientLight = RenderSettings.ambientLight;
            originalSun = RenderSettings.sun;

            GameObject walker = new GameObject("Player");
            walker.transform.SetParent(transform, false);
            walker.transform.localPosition = new Vector3(-1.65f, .02f, .55f);
            walker.layer = 2; // Ignore Raycast
            player = walker.AddComponent<CharacterController>();
            player.height = 1.75f;
            player.radius = .2f;
            player.center = Vector3.up * (player.height * .5f);
            player.skinWidth = .02f;
            player.minMoveDistance = 0;

            eyes = new GameObject("First-person view", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            eyes.transform.SetParent(walker.transform, false);
            eyes.transform.localPosition = Vector3.up * HeadHeight;
            eyes.clearFlags = CameraClearFlags.SolidColor;
            eyes.backgroundColor = new Color32(118, 166, 184, 255);
            eyes.fieldOfView = 65;
            eyes.nearClipPlane = .04f;
            UniversalAdditionalCameraData cameraData = eyes.GetUniversalAdditionalCameraData();
            cameraData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraData.antialiasingQuality = AntialiasingQuality.High;
            BuildAudio();
            StartCareer(shader);
        }

        private void BuildHouse(Shader shader, bool abandoned)
        {
            Material trim = ColoredMaterial(shader, new Color32(246, 232, 203, 255));
            Material siding = SurfaceMaterial(Surface.PaintedWood, abandoned ? new Color32(113, 116, 100, 255) : new Color32(171, 110, 81, 255), 1.35f);
            Material shade = SurfaceMaterial(Surface.Concrete, new Color32(145, 120, 104, 255), 1.3f);
            Material dark = SurfaceMaterial(Surface.PaintedWood, new Color32(44, 70, 72, 255));
            Material roof = SurfaceMaterial(Surface.Concrete, new Color32(69, 93, 94, 255), 1.1f);
            Material lawn = SurfaceMaterial(abandoned ? Surface.Soil : Surface.Grass,
                abandoned ? new Color32(115, 107, 85, 255) : new Color32(107, 126, 92, 255), 2.9f);
            Material path = SurfaceMaterial(Surface.Concrete, new Color32(163, 154, 139, 255), 1.7f);
            Material hardware = SurfaceMaterial(Surface.Metal, new Color32(207, 186, 147, 255), .18f);

            Box(world, "Ground", new Vector3(0, -.2f, 4.6f), new Vector3(1000, .4f, 1000), lawn, true);
            Box(world, "Walkway", new Vector3(0, .004f, 8), new Vector3(8.3f, .008f, 13), path);
            Box(world, "Foundation", new Vector3(0, .13f, 4.6f), new Vector3(6.22f, .26f, 4.62f), shade);
            Box(world, "Roof edge", new Vector3(0, 3.04f, 4.6f), new Vector3(6.65f, .18f, 5.05f), dark);
            Box(world, "Roof", new Vector3(0, 3.2f, 4.6f), new Vector3(6.35f, .23f, 4.85f), roof);
            Box(world, "Front door", new Vector3(0, 1.08f, 2.24f), new Vector3(1, 2.12f, .14f), dark, true);
            Box(world, "Door handle", new Vector3(.32f, 1.06f, 2.145f), new Vector3(.13f, .04f, .06f), hardware);

            Shader glassShader = GlassShader;
            BuildFacade("Front", new Vector3(0, 0, 2.26f), 0, 6.28f, siding, trim, glassShader, -1.65f, 1.65f);
            BuildFacade("Left", new Vector3(-3.14f, 0, 4.6f), 90, 4.68f, siding, trim, glassShader, 0);
            BuildFacade("Right", new Vector3(3.14f, 0, 4.6f), -90, 4.68f, siding, trim, glassShader, 0);
            BuildFacade("Back", new Vector3(0, 0, 6.94f), 180, 6.28f, siding, trim, glassShader, 0);
            if (!abandoned)
                BuildInterior();

            Material bark = SurfaceMaterial(Surface.Bark, new Color32(116, 85, 61, 255), .8f);
            Material leaves = SurfaceMaterial(Surface.Leaves, new Color32(75, 117, 87, 255), 1.4f);
            foreach (Vector3 tree in new[] { new Vector3(-4, 0, -.9f), new Vector3(2, 0, -2),
                new Vector3(6, 0, 5), new Vector3(-6, 0, 6), new Vector3(1, 0, 11) })
            {
                Box(world, "Tree trunk", tree + Vector3.up * .8f, new Vector3(.3f, 1.6f, .3f), bark, true);
                Box(world, "Tree crown", tree + Vector3.up * 2.15f, new Vector3(1.45f, 1.65f, 1.35f), leaves, true)
                    .transform.localRotation = Quaternion.Euler(0, 25, 0);
            }

        }

        private const float PaneWidth = 1.35f;
        private const float PaneHeight = 1.02f;
        private const float PaneCenter = 1.55f;
        private const float WallHeight = 3f;
        private const float WallOpeningClearance = .02f;

        private void BuildFacade(string label, Vector3 position, float rotation, float width,
            Material siding, Material trim, Shader glassShader, params float[] openings)
        {
            Transform facade = new GameObject($"{label} facade").transform;
            facade.SetParent(world, false);
            facade.SetLocalPositionAndRotation(position, Quaternion.Euler(0, rotation, 0));

            // Leave room for the frame inside the opening so its reveal never shares a plane with the wall.
            float halfOpeningHeight = PaneHeight / 2 + WallOpeningClearance;
            float halfOpeningWidth = PaneWidth / 2 + WallOpeningClearance;
            float sill = PaneCenter - halfOpeningHeight;
            float header = PaneCenter + halfOpeningHeight;
            Box(facade, "Below windows", new Vector3(0, sill / 2, .12f), new Vector3(width, sill, .2f), siding, true);
            Box(facade, "Above windows", new Vector3(0, (header + WallHeight) / 2, .12f),
                new Vector3(width, WallHeight - header, .2f), siding, true);

            float left = -width / 2;
            foreach (float center in openings)
            {
                AddWallSpan(facade, left, center - halfOpeningWidth, halfOpeningHeight, siding);
                AddWindow(facade, glassShader, trim, center);
                left = center + halfOpeningWidth;
            }

            AddWallSpan(facade, left, width / 2, halfOpeningHeight, siding);
        }

        private void AddWallSpan(Transform facade, float left, float right, float halfOpeningHeight, Material siding)
        {
            Box(facade, "Between openings", new Vector3((left + right) / 2, PaneCenter, .12f),
                new Vector3(right - left, halfOpeningHeight * 2, .2f), siding, true);
        }

        private void BuildInterior()
        {
            Material wood = SurfaceMaterial(Surface.Timber, new Color32(142, 91, 65, 255), 1.55f);
            Material trim = SurfaceMaterial(Surface.Plaster, new Color32(236, 221, 196, 255));
            Material dark = SurfaceMaterial(Surface.Metal, new Color32(58, 65, 68, 255), .4f);
            Material fabric = SurfaceMaterial(Surface.Fabric, new Color32(119, 156, 137, 255), .49f);
            Material cushion = SurfaceMaterial(Surface.Fabric, new Color32(225, 177, 118, 255), .27f);
            Transform room = new GameObject("Living room").transform;
            room.SetParent(world, false);
            room.localPosition = new Vector3(0, .27f, 4.6f);

            Box(room, "Wood floor", new Vector3(0, .02f, 0), new Vector3(5.95f, .04f, 4.3f), wood);
            Box(room, "Ceiling", new Vector3(0, 2.65f, 0), new Vector3(5.95f, .07f, 4.3f), trim);
            Box(room, "Rug", new Vector3(-.55f, .047f, .08f), new Vector3(3.15f, .014f, 2.45f), fabric);

            Box(room, "Sofa seat", new Vector3(-1.35f, .46f, .95f), new Vector3(2.2f, .45f, .85f), fabric);
            Box(room, "Sofa back", new Vector3(-1.35f, .75f, 1.31f), new Vector3(2.2f, .83f, .2f), fabric);
            Box(room, "Sofa cushion", new Vector3(-1.9f, .8f, 1.02f), new Vector3(.44f, .35f, .23f), cushion)
                .transform.localRotation = Quaternion.Euler(0, 0, -12);

            Box(room, "Coffee table pedestal", new Vector3(-.45f, .25f, -.17f), new Vector3(.66f, .43f, .48f), dark);
            Box(room, "Coffee table top", new Vector3(-.45f, .5f, -.17f), new Vector3(1.13f, .085f, .7f), wood);
            Box(room, "Book", new Vector3(-.19f, .567f, -.21f), new Vector3(.25f, .044f, .32f), trim);

            Box(room, "Cabinet", new Vector3(1.64f, .61f, .78f), new Vector3(1.2f, 1.16f, .55f), wood);
            Box(room, "Cabinet doors", new Vector3(1.64f, .61f, .49f), new Vector3(1.05f, .96f, .045f), trim);
            Box(room, "Lamp stand", new Vector3(1.91f, 1.36f, .8f), new Vector3(.055f, .35f, .055f), dark);
            Box(room, "Lamp shade", new Vector3(1.91f, 1.65f, .8f), new Vector3(.37f, .28f, .37f), cushion);
            AddPointLight(room, "Living room lamp", new Vector3(1.91f, 1.46f, .58f), new Color(1f, .83f, .65f), 1.55f, 4f);
        }

        private void AddWindow(Transform facade, Shader shader, Material trim, float center)
        {
            Transform frame = new GameObject($"Window {windows.Count + 1:00}").transform;
            frame.SetParent(facade, false);
            frame.localPosition = new Vector3(center, PaneCenter, 0);

            // Hide the cut edge of the pane behind the frame on both sides.
            const float frameOverlap = .004f;
            MeshCollider collider = AddCleanablePane(frame, shader, Vector3.forward * .008f,
                new Vector2(PaneWidth + frameOverlap * 2, PaneHeight + frameOverlap * 2));

            // Carry the frame through the opening. The jambs meet the sill at its top face.
            AddFramePiece(frame, collider, trim, "Left jamb", new Vector3(-.715f, .04f, .085f), new Vector3(.08f, 1.1f, .34f));
            AddFramePiece(frame, collider, trim, "Right jamb", new Vector3(.715f, .04f, .085f), new Vector3(.08f, 1.1f, .34f));
            AddFramePiece(frame, collider, trim, "Header", new Vector3(0, .55f, .085f), new Vector3(1.35f, .08f, .34f));
            AddFramePiece(frame, collider, trim, "Sill", new Vector3(0, -.55f, .0675f), new Vector3(1.55f, .08f, .385f));
        }

        private MeshCollider AddCleanablePane(Transform parent, Shader shader, Vector3 position, Vector2 size)
        {
            int number = windows.Count + 1;
            GameObject pane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pane.name = $"Cleanable glass {number:00}";
            pane.transform.SetParent(parent, false);
            pane.transform.localPosition = position;
            pane.transform.localScale = new Vector3(size.x, size.y, 1);
            if (!pane.TryGetComponent(out MeshCollider collider))
                collider = pane.AddComponent<MeshCollider>();
            collider.sharedMesh = pane.GetComponent<MeshFilter>().sharedMesh;
            WindowGlass glass = new WindowGlass(shader, number);
            pane.GetComponent<Renderer>().sharedMaterial = glass.Material;
            windows.Add(collider, glass);
            return collider;
        }

        private void AddFramePiece(Transform frame, MeshCollider pane, Material trim, string label, Vector3 position, Vector3 size)
        {
            Collider piece = Box(frame, label, position, size, trim, true).GetComponent<Collider>();
            windowFrames.Add(piece, pane);
        }

        private Material ColoredMaterial(Shader shader, Color32 color)
        {
            Material material = new Material(shader) { color = color };
            sceneryMaterials.Add(material);
            return material;
        }

        private GameObject Box(Transform parent, string label, Vector3 center, Vector3 size, Material material,
            bool solid = false)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = center;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            TileSurfaceMesh(box.GetComponent<MeshFilter>(), size, material);
            if (!solid)
            {
                box.layer = 2; // Ignore Raycast while the collider is pending destruction.
                Destroy(box.GetComponent<Collider>());
            }

            return box;
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (HandleCareerInput(keyboard) || mouse == null)
            {
                StopMovementAudio();
                return;
            }

            if (keyboard?.escapeKey.wasPressedThisFrame == true)
                Cursor.lockState = CursorLockMode.None;

            if (Cursor.lockState != CursorLockMode.Locked)
            {
                StopSpray();
                StopMovementAudio();
                aimedWindow = null;
                tools[(int)selectedTool].gameObject.SetActive(false);
                ClearStroke();
                if (mouse.leftButton.wasPressedThisFrame && keyboard?.escapeKey.wasPressedThisFrame != true)
                    Cursor.lockState = CursorLockMode.Locked;
                return;
            }

            Vector2 delta = mouse.delta.ReadValue() * .16f;
            yaw = Mathf.Repeat(yaw + delta.x + 180, 360) - 180;
            pitch = Mathf.Clamp(pitch - delta.y, -85, 85);
            player.transform.localRotation = Quaternion.Euler(0, yaw + HighRiseFacing, 0);
            eyes.transform.localRotation = Quaternion.Euler(pitch, 0, 0);

            if (keyboard != null)
            {
                float sideways = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                float forward = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                Vector3 before = player.transform.localPosition;
                MovePlayer(sideways, forward);
                UpdateWalkAudio(before);
            }

            if (activeJob == null || onHighRiseRoof)
                return;

            if (keyboard?.digit1Key.wasPressedThisFrame == true)
                SelectTool(CleaningTool.Foam);
            else if (keyboard?.digit2Key.wasPressedThisFrame == true)
                SelectTool(CleaningTool.Squeegee);
            else if (keyboard?.digit3Key.wasPressedThisFrame == true)
                SelectTool(CleaningTool.Polish);
            else if (keyboard?.digit4Key.wasPressedThisFrame == true)
                SelectTool(CleaningTool.Cloth);
            else if (mouse.scroll.ReadValue().y != 0)
            {
                int step = mouse.scroll.ReadValue().y > 0 ? 1 : -1;
                SelectTool((CleaningTool)(((int)selectedTool + step + tools.Length) % tools.Length));
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                int tool = (int)selectedTool;
                toolRotationSteps[tool] = (toolRotationSteps[tool] + 1) % 8;
                strokeWindow = null;
                PlaySound(Sound.Tool, .25f);
            }

            if (UsingSprayer)
            {
                Transform sprayer = tools[(int)selectedTool];
                sprayer.localRotation = Quaternion.AngleAxis(ToolAngle, Vector3.forward) * SprayerRestRotation;
                sprayer.gameObject.SetActive(true);
            }
            UpdateCleaning(mouse.leftButton.isPressed);
        }

        private void SelectTool(CleaningTool tool)
        {
            if (selectedTool == tool)
                return;

            tools[(int)selectedTool].gameObject.SetActive(false);
            selectedTool = tool;
            PlaySound(Sound.Tool, .29f);
            strokeWindow = null;
            StopSpray();
        }

        private void UpdateCleaning(bool usingTool)
        {
            SetSoundLoop(sprayAudio, selectedTool == CleaningTool.Foam ? Sound.Foam : Sound.Polish,
                UsingSprayer && usingTool, .24f);
            aimedWindow = null;
            Ray ray = new Ray(eyes.transform.position, eyes.transform.forward);
            bool hasContact = TryGetWindowContact(ray, out RaycastHit hit, out float distance)
                && windows.TryGetValue(hit.collider, out aimedWindow) && distance <= cleaningReach;
            if (UsingSprayer)
            {
                FitSprayer(distance);
                if (usingTool)
                    EmitSpray(ray, distance, hasContact ? hit : (RaycastHit?)null);
                else
                    StopSpray();
            }

            if (!hasContact)
            {
                ClearStroke();
                return;
            }

            withinReach = true;
            if (!UsingSprayer)
            {
                Transform model = tools[(int)selectedTool];
                model.gameObject.SetActive(true);
                Quaternion rotation = hit.collider.transform.rotation * Quaternion.AngleAxis(ToolAngle, Vector3.forward);
                model.SetPositionAndRotation(hit.point + hit.normal * .04f, rotation);
            }

            if (!usingTool)
            {
                strokeWindow = null;
                return;
            }

            Vector2 uv = hit.textureCoord;
            Vector2 start = strokeWindow == aimedWindow ? previousUv : uv;
            Vector3 paneScale = hit.collider.transform.lossyScale;
            bool wasComplete = aimedWindow.IsComplete;
            bool changed = aimedWindow.ApplyStroke(start, uv, selectedTool, EquippedGear((int)selectedTool).RadiusMeters,
                ToolAngle, new Vector2(paneScale.x, paneScale.y));
            UpdateWipeAudio(changed, !wasComplete && aimedWindow.IsComplete);
            strokeWindow = aimedWindow;
            previousUv = uv;
        }

        private bool TryGetWindowContact(Ray ray, out RaycastHit hit, out float distance)
        {
            distance = 0;
            if (!Physics.Raycast(ray, out hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            distance = hit.distance;
            if (!windowFrames.TryGetValue(hit.collider, out MeshCollider pane))
                return windows.ContainsKey(hit.collider);

            // Only a hit on this pane's own trim gets edge assistance. Walls still block the tool.
            Transform glass = pane.transform;
            Vector3 normal = -glass.forward;
            Plane plane = new Plane(normal, glass.position);
            if (Vector3.Dot(ray.direction, normal) >= -.05f || !plane.Raycast(ray, out float alongRay))
                return false;

            Vector3 local = glass.InverseTransformPoint(ray.GetPoint(alongRay));
            Vector3 edge = glass.TransformPoint(new Vector3(
                Mathf.Clamp(local.x, -.4999f, .4999f), Mathf.Clamp(local.y, -.4999f, .4999f), 0));
            if (Vector3.Distance(ray.GetPoint(alongRay), edge) > .11f
                || !pane.Raycast(new Ray(edge + normal * .02f, -normal), out hit, .04f))
                return false;

            distance = Vector3.Distance(ray.origin, hit.point);
            return true;
        }

        private void ClearStroke()
        {
            withinReach = false;
            strokeWindow = null;
            if (!UsingSprayer)
                tools[(int)selectedTool].gameObject.SetActive(false);
        }

        private void OnGUI()
        {
            DrawCareer();
            if (activeJob == null || onHighRiseRoof || panel != CareerPanel.None)
                return;

            int completed = 0;
            foreach (WindowGlass glass in windows.Values)
                if (glass.IsComplete)
                    completed++;

            bool locked = Cursor.lockState == CursorLockMode.Locked;
            GUI.Box(new Rect(16, 16, 378, 111), GUIContent.none);
            GUI.Label(new Rect(28, 23, 306, 24), $"WIPE UP     {completed}/{windows.Count} windows finished");
            string status = "Look at a window";
            if (aimedWindow != null)
                status = $"Window {aimedWindow.Number:00}  /  {aimedWindow.Percent}% clean  /  {aimedWindow.BuffedPercent}% buffed"
                    + (withinReach ? "" : "  /  Move closer");
            GUI.Label(new Rect(28, 47, 354, 24), locked ? status : "Click the Game view to start");
            GUI.Label(new Rect(28, 70, 354, 24), "1–4 / Wheel  Tool  |  RMB  Rotate 45°");
            GUI.Label(new Rect(28, 92, 354, 20), "WASD move  |  Tab phone  |  Esc release mouse");
            DrawEquippedToolHud();

            if (locked && (UsingSprayer || !withinReach))
            {
                float x = Screen.width * .5f;
                float y = Screen.height * .5f;
                GUI.DrawTexture(new Rect(x - 4, y, 9, 1), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x, y - 4, 1, 9), Texture2D.whiteTexture);
            }
        }

        private void DrawEquippedToolHud()
        {
            float width = Mathf.Min(304f, Screen.width - 32f);
            if (width < 170f)
                return;

            int equipped = (int)selectedTool;
            Rect card = new Rect(Screen.width - width - 16, Screen.height - 117, width, 101);
            Fill(card, new Color32(22, 30, 39, 240), 9);

            for (int slot = 0; slot < tools.Length; slot++)
            {
                bool current = slot == equipped;
                Rect key = new Rect(card.x + 12 + slot * 32, card.y + 10, 28, 23);
                Fill(key, current ? new Color32(88, 193, 158, 255) : new Color32(55, 67, 80, 255), 5);
                Text(key, (slot + 1).ToString(), 13, current ? Ink : Color.white, true, TextAnchor.MiddleCenter);
            }

            Text(new Rect(card.x + 12, card.y + 39, width - 24, 26), EquippedGear(equipped).Name, 17, Color.white, true);
            string instruction = selectedTool switch
            {
                CleaningTool.Foam => "Hold LMB to spray foam",
                CleaningTool.Squeegee => "Hold LMB to wipe foam",
                CleaningTool.Polish => "Hold LMB to spray polish",
                _ => "Hold LMB to buff polish"
            };
            Text(new Rect(card.x + 12, card.y + 68, width - 24, 22), instruction, 13,
                new Color32(198, 216, 222, 255));
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR
            if (previousEditorFrameRate.HasValue)
                Application.targetFrameRate = previousEditorFrameRate.Value;
#endif
            Cursor.lockState = CursorLockMode.None;
            if (eyes != null)
                ReleaseSurfaceResources();
            foreach (AudioClip clip in sounds.Values)
                Destroy(clip);
            foreach (WindowGlass window in windows.Values)
                window.Release();
            foreach (Material material in sceneryMaterials)
                Destroy(material);
        }
    }
}
