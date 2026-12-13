using UnityEngine;

namespace WipeUp
{
    public sealed partial class WindowPrototype
    {
        private const int GlassRows = 8;
        private const int GlassColumns = 3;
        private const float HighRiseWidth = 8.4f;
        private const float GlassBottom = .95f;
        private const float GlassRowHeight = 4.5f;
        private const float GlassJoint = .014f;
        private const float HighRiseStandOff = .93f;
        private const float RoofThickness = .52f;
        private const float RoofHeight = GlassBottom + GlassRows * GlassRowHeight + RoofThickness;
        private const float DockTolerance = .035f;
        private const float RoofDockInset = .95f;
        private const float RoofDockReach = 1.05f;
        private static readonly Vector3 HighRiseCenter = new Vector3(0, 0, 6.4f);

        private int highRiseFace;
        private bool onHighRiseRoof;
        private bool AtHighRiseDock => !onHighRiseRoof && player.transform.localPosition.y >= RoofHeight - DockTolerance;
        private float highRiseOffset;
        private float HighRiseFacing => highRiseFace * 90f;

        private void BuildHighRise()
        {
            Material stone = SurfaceMaterial(Surface.Concrete, new Color32(157, 154, 147, 255), 3.7f);
            Material concrete = SurfaceMaterial(Surface.Concrete, new Color32(94, 105, 118, 255), 2.4f);
            Material steel = SurfaceMaterial(Surface.Metal, new Color32(71, 85, 97, 255), 1.2f);
            Material deck = SurfaceMaterial(Surface.Metal, new Color32(206, 155, 83, 255), .68f);
            float glassTop = GlassBottom + GlassRows * GlassRowHeight;
            float pitch = HighRiseWidth / GlassColumns;

            Box(world, "Tower plaza", new Vector3(0, -.2f, 6.4f), new Vector3(140, .4f, 110), stone, true);
            Box(world, "Plinth", HighRiseCenter + Vector3.up * (GlassBottom / 2),
                new Vector3(HighRiseWidth, GlassBottom, HighRiseWidth), concrete, true);
            Box(world, "Tower roof", HighRiseCenter + Vector3.up * (glassTop + RoofThickness / 2),
                new Vector3(HighRiseWidth, RoofThickness, HighRiseWidth), concrete, true);
            for (int edge = 0; edge < 4; edge++)
            {
                Quaternion rotation = Quaternion.Euler(0, edge * 90f, 0);
                Vector3 position = HighRiseCenter + Vector3.up * (RoofHeight + .375f)
                    + rotation * Vector3.back * (HighRiseWidth / 2 - .11f);
                BuildRoofDock(edge, deck, steel);
                Box(world, "Roof parapet", position, new Vector3(edge % 2 == 0 ? HighRiseWidth : HighRiseWidth - .44f, .75f, .22f), concrete, true)
                    .transform.localRotation = rotation;
            }
            Box(world, "Elevator core", HighRiseCenter + Vector3.up * (glassTop / 2),
                new Vector3(2.65f, glassTop, 2.65f), concrete, true);
            for (int row = 0; row < GlassRows; row++)
            {
                float floorHeight = GlassBottom + row * GlassRowHeight;
                Box(world, "Office floor slab", HighRiseCenter + Vector3.up * floorHeight,
                    new Vector3(HighRiseWidth - .56f, .18f, HighRiseWidth - .56f), stone);
            }

            Shader glass = GlassShader;
            for (int face = 0; face < 4; face++)
            {
                Quaternion rotation = Quaternion.Euler(0, face * 90f, 0);
                Transform facade = new GameObject($"Glass facade {face + 1}").transform;
                facade.SetParent(world, false);
                facade.SetLocalPositionAndRotation(HighRiseCenter + rotation * Vector3.back * (HighRiseWidth / 2), rotation);
                for (int row = 0; row < GlassRows; row++)
                    for (int column = 0; column < GlassColumns; column++)
                        AddCleanablePane(facade, glass, new Vector3((column - 1) * pitch,
                            GlassBottom + (row + .5f) * GlassRowHeight, 0),
                            new Vector2(pitch - GlassJoint, GlassRowHeight - GlassJoint));
            }

            for (int block = 0; block < 8; block++)
            {
                float height = 7f + block % 4 * 4f;
                float side = block < 4 ? -1 : 1;
                Box(world, "Surrounding office block", new Vector3(side * (16f + (block % 2) * 5f),
                    height / 2, -13f + (block % 4) * 13f), new Vector3(5.5f, height, 7f), concrete);
            }

            BuildLift(deck, steel);
        }

        private Vector3 HighRiseLiftPosition(float height)
        {
            Quaternion facing = Quaternion.Euler(0, HighRiseFacing, 0);
            return HighRiseCenter + Vector3.up * height
                + facing * new Vector3(highRiseOffset, 0, -HighRiseWidth / 2 - HighRiseStandOff);
        }

        private void StepOntoHighRiseRoof()
        {
            if (!AtHighRiseDock)
                return;

            onHighRiseRoof = true;
            PlaySound(Sound.Dock, .34f);
            Quaternion facing = Quaternion.Euler(0, HighRiseFacing, 0);
            float insetOffset = Mathf.Clamp(highRiseOffset, -HighRiseWidth / 2 + .65f, HighRiseWidth / 2 - .65f);
            player.transform.SetLocalPositionAndRotation(HighRiseCenter + Vector3.up * (RoofHeight + .02f)
                + facing * new Vector3(insetOffset, 0, -HighRiseWidth / 2 + 1.1f), facing);
            yaw = pitch = 0;
            eyes.transform.localRotation = Quaternion.identity;
            player.enabled = true;
            tools[(int)selectedTool].gameObject.SetActive(false);
            aimedWindow = null;
            ClearStroke();
            StopSpray(clearParticles: true);
            Physics.SyncTransforms();
        }

        private static Vector3 RoofDockPosition(int face)
        {
            Quaternion facing = Quaternion.Euler(0, face * 90f, 0);
            return HighRiseCenter + Vector3.up * RoofHeight
                + facing * Vector3.back * (HighRiseWidth / 2 - RoofDockInset);
        }

        private void BuildRoofDock(int face, Material deck, Material steel)
        {
            Transform dock = new GameObject($"Facade {face + 1} boarding point").transform;
            dock.SetParent(world, false);
            dock.SetLocalPositionAndRotation(RoofDockPosition(face), Quaternion.Euler(0, face * 90f, 0));
            Box(dock, "Boarding marker", Vector3.up * .012f, new Vector3(1.6f, .024f, .95f), deck);
            foreach (float side in new[] { -.68f, .68f })
            {
                Box(dock, "Dock post", new Vector3(side, .42f, -.44f), new Vector3(.095f, .84f, .095f), steel);
                Box(dock, "Yellow post cap", new Vector3(side, .81f, -.44f), new Vector3(.13f, .1f, .13f), deck);
            }
        }

        private int NearbyRoofDock()
        {
            Vector3 position = player.transform.localPosition;
            float closest = RoofDockReach * RoofDockReach;
            int dock = -1;
            for (int face = 0; face < 4; face++)
            {
                Vector3 offset = position - RoofDockPosition(face);
                float distance = offset.x * offset.x + offset.z * offset.z;
                if (distance <= closest)
                {
                    closest = distance;
                    dock = face;
                }
            }

            return dock;
        }

        private void BoardHighRiseFacade(int face)
        {
            bool hadMouseLock = Cursor.lockState == CursorLockMode.Locked;
            onHighRiseRoof = false;
            highRiseFace = face;
            highRiseOffset = 0;
            Quaternion facing = Quaternion.Euler(0, HighRiseFacing, 0);
            SpawnAt(HighRiseLiftPosition(RoofHeight));
            PlaySound(Sound.Dock, .34f);
            player.transform.localRotation = facing;
            lift.localRotation = facing;
            if (hadMouseLock)
                Cursor.lockState = CursorLockMode.Locked;
        }

        private void MoveHighRiseLift(Vector3 input)
        {
            float sideLimit = HighRiseWidth / 2 - .12f;
            highRiseOffset = Mathf.Clamp(highRiseOffset + input.x * WalkSpeed * Time.deltaTime, -sideLimit, sideLimit);
            float height = Mathf.Clamp(player.transform.localPosition.y + input.z * 3.3f * Time.deltaTime, .02f, RoofHeight);
            Vector3 position = HighRiseLiftPosition(height);
            player.transform.localPosition = position;
            lift.localPosition = position;
        }
    }
}
