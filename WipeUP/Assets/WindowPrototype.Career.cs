using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WipeUp
{
    public sealed partial class WindowPrototype
    {
        private enum CareerPanel { None, Phone, Upgrades, Settlement }
        private enum Site { Abandoned, House, MidRise, HighRise }

        private sealed class Job
        {
            public readonly Site Site;
            public readonly string Name;
            public readonly string Description;
            public readonly int RequiredReputation;
            public readonly int Payment;
            public readonly int BonusPerWindow;
            public readonly int ReputationReward;

            public Job(Site site, string name, string description, int requiredReputation, int payment,
                int bonusPerWindow, int reputationReward)
            {
                Site = site;
                Name = name;
                Description = description;
                RequiredReputation = requiredReputation;
                Payment = payment;
                BonusPerWindow = bonusPerWindow;
                ReputationReward = reputationReward;
            }
        }

        [Serializable]
        private sealed class CareerProgress
        {
            public int money = 120;
            public int reputation;
            public int[] upgrades = new int[4];
        }

        private const string SaveKey = "WipeUp.Career.v1";
        private const float ConsoleReach = 2.4f;
        private const float LiftMinHeight = 3f;
        private const float LiftMaxHeight = 18f;
        private static readonly Job[] Jobs =
        {
            new Job(Site.Abandoned, "Abandoned house", "Five ground-level windows on an empty property.", 0, 140, 18, 2),
            new Job(Site.House, "Riverside residence", "Five windows around an occupied house.", 2, 230, 30, 3),
            new Job(Site.MidRise, "Skyline Offices | Mid-rise", "Nine framed windows across three levels.", 5, 560, 55, 5),
            new Job(Site.HighRise, "Meridian Tower | High-rise", "96 frameless glass panels across four facades.", 10, 4600, 65, 12)
        };

        private CareerProgress progress;
        private CareerPanel panel;
        private Job activeJob;
        private Vector2 jobListScroll;
        private Shader careerShader;
        private Transform world;
        private Transform lift;
        private Collider computer;
        private int toolMaterialCount;
        private int paidPolishedWindows;
        private int paidWindowCount;
        private string upgradeNotice;

        private Shader GlassShader => windowShader != null ? windowShader : Shader.Find("Wipe Up/Window Glass");

        private void StartCareer(Shader shader)
        {
            careerShader = shader;
            progress = PlayerPrefs.HasKey(SaveKey)
                ? JsonUtility.FromJson<CareerProgress>(PlayerPrefs.GetString(SaveKey)) ?? new CareerProgress()
                : new CareerProgress();
            BuildTools();
            BuildSprayEffect();
            toolMaterialCount = sceneryMaterials.Count;
            EnterWorkshop();
        }

        private void SaveCareer()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        private void EnterWorkshop()
        {
            activeJob = null;
            jobListScroll = Vector2.zero;
            ReplaceWorld("Workshop");
            BuildWorkshop();
            LightLocation(workshop: true);
            SpawnAt(new Vector3(0, .02f, -1.55f));
        }

        private void AcceptJob(Job job)
        {
            if (activeJob != null || progress.reputation < job.RequiredReputation)
                return;

            activeJob = job;
            ReplaceWorld(job.Name);
            LightLocation(workshop: false);
            if (job.Site == Site.HighRise)
            {
                BuildHighRise();
                SpawnAt(HighRiseLiftPosition(.02f));
            }
            else if (job.Site == Site.MidRise)
            {
                BuildMidRise();
                SpawnAt(new Vector3(-2, LiftMinHeight, 1.38f));
            }
            else
            {
                BuildHouse(careerShader, job.Site == Site.Abandoned);
                SpawnAt(new Vector3(-1.65f, .02f, .5f));
            }
        }

        private void ReplaceWorld(string worldName)
        {
            if (world != null)
            {
                world.gameObject.SetActive(false);
                Destroy(world.gameObject);
            }

            foreach (WindowGlass glass in windows.Values)
                glass.Release();
            windows.Clear();
            windowFrames.Clear();
            for (int index = toolMaterialCount; index < sceneryMaterials.Count; index++)
            {
                Material material = sceneryMaterials[index];
                materialTileSizes.Remove(material);
                Destroy(material);
            }
            sceneryMaterials.RemoveRange(toolMaterialCount, sceneryMaterials.Count - toolMaterialCount);

            computer = null;
            lift = null;
            highRiseFace = 0;
            onHighRiseRoof = false;
            highRiseOffset = 0;
            aimedWindow = null;
            ClearStroke();
            tools[(int)selectedTool].gameObject.SetActive(false);
            selectedTool = CleaningTool.Foam;

            world = new GameObject(worldName).transform;
            world.SetParent(transform, false);
        }

        private void SpawnAt(Vector3 position)
        {
            player.enabled = false;
            player.transform.SetLocalPositionAndRotation(position, Quaternion.identity);
            eyes.transform.localRotation = Quaternion.identity;
            yaw = pitch = 0;
            player.enabled = lift == null;
            if (lift != null)
                lift.localPosition = position;
            Physics.SyncTransforms();
            SetPanel(CareerPanel.None);
        }

        private void BuildWorkshop()
        {
            Material walls = SurfaceMaterial(Surface.Plaster, new Color32(75, 106, 113, 255), 1.7f);
            Material wood = SurfaceMaterial(Surface.Timber, new Color32(155, 115, 82, 255), .95f);
            Material floor = SurfaceMaterial(Surface.Timber, new Color32(132, 109, 90, 255), 1.6f);
            Material steel = SurfaceMaterial(Surface.Metal, new Color32(52, 63, 69, 255), .6f);
            Material electronics = SurfaceMaterial(Surface.Plastic, new Color32(37, 51, 59, 255), .42f);
            Material screen = ColoredMaterial(careerShader, new Color32(107, 206, 184, 255));
            Box(world, "Floor", new Vector3(0, -.1f, 0), new Vector3(7, .2f, 6), floor, true);
            Box(world, "Front wall", new Vector3(0, 1.5f, 3), new Vector3(7, 3, .2f), walls, true);
            Box(world, "Back wall", new Vector3(0, 1.5f, -3), new Vector3(7, 3, .2f), walls, true);
            Box(world, "Left wall", new Vector3(-3.5f, 1.5f, 0), new Vector3(.2f, 3, 6), walls, true);
            Box(world, "Right wall", new Vector3(3.5f, 1.5f, 0), new Vector3(.2f, 3, 6), walls, true);
            Box(world, "Ceiling", new Vector3(0, 3f, 0), new Vector3(7, .15f, 6), walls);
            Box(world, "Work desk", new Vector3(0, .91f, .67f), new Vector3(2.8f, .13f, .85f), wood, true);
            Box(world, "Desk pedestal left", new Vector3(-1.13f, .43f, .7f), new Vector3(.35f, .86f, .65f), steel);
            Box(world, "Desk pedestal right", new Vector3(1.13f, .43f, .7f), new Vector3(.35f, .86f, .65f), steel);
            Box(world, "Monitor housing", new Vector3(0, 1.51f, .67f), new Vector3(.89f, .55f, .15f), electronics);
            Box(world, "Monitor stand", new Vector3(0, 1.11f, .67f), new Vector3(.17f, .32f, .2f), steel);
            computer = Box(world, "Upgrade computer", new Vector3(0, 1.51f, .58f), new Vector3(.8f, .46f, .04f),
                screen, true).GetComponent<Collider>();
            Box(world, "Keyboard", new Vector3(0, .99f, .35f), new Vector3(.58f, .03f, .18f), electronics);
            Box(world, "Equipment locker", new Vector3(2.65f, 1, 2.55f), new Vector3(1.1f, 2, .62f), steel, true);
            Box(world, "Locker stripe", new Vector3(2.65f, 1.52f, 2.225f), new Vector3(.8f, .07f, .02f), screen);
        }

        private void BuildMidRise()
        {
            Material masonry = SurfaceMaterial(Surface.Concrete, new Color32(115, 143, 153, 255), 2.8f);
            Material pavement = SurfaceMaterial(Surface.Concrete, new Color32(145, 143, 137, 255), 3.7f);
            Material trim = ColoredMaterial(careerShader, new Color32(211, 223, 223, 255));
            Material steel = SurfaceMaterial(Surface.Metal, new Color32(71, 85, 97, 255), 1.2f);
            Material building = SurfaceMaterial(Surface.Concrete, new Color32(69, 82, 94, 255), 2.8f);
            Material deck = SurfaceMaterial(Surface.Metal, new Color32(206, 155, 83, 255), .68f);

            Box(world, "City plaza", new Vector3(0, -.2f, 4), new Vector3(140, .4f, 90), pavement, true);
            Box(world, "Office tower core", new Vector3(0, 11, 6.1f), new Vector3(8, 22, 6.9f), building, true);
            foreach (float height in new[] { LiftMinHeight, 10f, LiftMaxHeight })
            {
                BuildFacade("Office level", new Vector3(0, height, 2.26f), 0, 8, masonry, trim, GlassShader, -2f, 0f, 2f);
                Box(world, "Office ceiling slab", new Vector3(0, height + 2.75f, 2.55f), new Vector3(8, .18f, .6f), masonry);
            }

            // Solid infill joins the occupied levels into one continuous facade.
            AddTowerBand(0, LiftMinHeight, masonry);
            AddTowerBand(LiftMinHeight + WallHeight, 10f, masonry);
            AddTowerBand(10f + WallHeight, LiftMaxHeight, masonry);
            AddTowerBand(LiftMaxHeight + WallHeight, 22f, masonry);
            for (int index = 0; index < 5; index++)
            {
                float height = 9 + index * 3;
                Box(world, "Neighboring building", new Vector3(-13 + index * 7, height / 2, -12),
                    new Vector3(4.6f, height, 6), building);
            }

            BuildLift(deck, steel);
        }

        private void BuildLift(Material deck, Material steel)
        {
            lift = new GameObject("Suspended work platform").transform;
            lift.SetParent(world, false);
            Box(lift, "Platform deck", new Vector3(0, -.09f, 0), new Vector3(2.6f, .18f, 1.45f), deck);
            Box(lift, "Rear rail", new Vector3(0, .8f, -.66f), new Vector3(2.6f, .09f, .1f), steel);
            foreach (float side in new[] { -1.23f, 1.23f })
                Box(lift, "Upright", new Vector3(side, .43f, -.66f), new Vector3(.09f, .95f, .09f), steel);
        }

        private void AddTowerBand(float bottom, float top, Material material)
        {
            Box(world, "Tower facade infill", new Vector3(0, (bottom + top) / 2, 2.38f),
                new Vector3(8, top - bottom, .2f), material, true);
        }

        private void MovePlayer(float sideways, float forward)
        {
            Vector3 input = Vector3.ClampMagnitude(new Vector3(sideways, 0, forward), 1);
            if (lift == null || onHighRiseRoof)
            {
                Vector3 velocity = player.transform.TransformDirection(input) * WalkSpeed + Vector3.down * 3f;
                player.Move(velocity * Time.deltaTime);
                return;
            }

            if (activeJob?.Site == Site.HighRise)
            {
                MoveHighRiseLift(input);
                return;
            }

            Vector3 location = player.transform.localPosition;
            location.x = Mathf.Clamp(location.x + input.x * WalkSpeed * Time.deltaTime, -2.8f, 2.8f);
            location.y = Mathf.Clamp(location.y + input.z * 3.3f * Time.deltaTime, LiftMinHeight, LiftMaxHeight);
            player.transform.localPosition = location;
            lift.localPosition = location;
        }

        private bool AtComputer()
        {
            return computer != null && Physics.Raycast(eyes.transform.position, eyes.transform.forward, out RaycastHit hit,
                ConsoleReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == computer;
        }

        private bool HandleCareerInput(Keyboard keyboard)
        {
            if (panel == CareerPanel.Settlement)
                return true;

            if (keyboard?.tabKey.wasPressedThisFrame == true)
            {
                SetPanel(panel == CareerPanel.Phone ? CareerPanel.None : CareerPanel.Phone);
                return true;
            }

            if (panel != CareerPanel.None)
            {
                if (keyboard?.escapeKey.wasPressedThisFrame == true)
                    SetPanel(CareerPanel.None);
                return true;
            }

            if (keyboard?.eKey.wasPressedThisFrame == true && activeJob?.Site == Site.HighRise)
            {
                if (onHighRiseRoof)
                {
                    int dock = NearbyRoofDock();
                    if (dock >= 0)
                        BoardHighRiseFacade(dock);
                    return true;
                }

                if (AtHighRiseDock)
                {
                    StepOntoHighRiseRoof();
                    return true;
                }
            }

            if (keyboard?.eKey.wasPressedThisFrame == true && AtComputer())
            {
                upgradeNotice = "";
                SetPanel(CareerPanel.Upgrades);
                return true;
            }

            return false;
        }

        private void SetPanel(CareerPanel next)
        {
            StopSpray(clearParticles: true);
            StopMovementAudio();
            if (next is CareerPanel.Phone or CareerPanel.Upgrades)
                PlaySound(next == CareerPanel.Phone ? Sound.Phone : Sound.Click, .34f);
            panel = next;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            tools[(int)selectedTool].gameObject.SetActive(false);
            aimedWindow = null;
            ClearStroke();
        }

        private void BuyUpgrade(int index)
        {
            int level = EquippedTier(index);
            int price = UpgradePrice(level);
            if (level >= MaxUpgradeLevel || progress.money < price)
                return;

            progress.money -= price;
            progress.upgrades[index] = level + 1;
            EquipPurchasedGear(index);
            PlaySound(Sound.Buy, .40f);
            upgradeNotice = $"Equipped: {EquippedGear(index).Name}";
            SaveCareer();
        }

        private static int UpgradePrice(int level) => 90 * (level + 1);

        private void CountJobWindows(out int clean, out int polished)
        {
            clean = 0;
            polished = 0;
            foreach (WindowGlass glass in windows.Values)
            {
                if (glass.IsClean)
                    clean++;
                if (glass.IsComplete)
                    polished++;
            }
        }

        private void CallCustomer()
        {
            if (panel != CareerPanel.Phone || activeJob == null || windows.Count == 0)
                return;

            CountJobWindows(out int clean, out int polished);
            if (clean != windows.Count)
                return;

            paidWindowCount = windows.Count;
            paidPolishedWindows = polished;
            progress.money += activeJob.Payment + paidPolishedWindows * activeJob.BonusPerWindow;
            progress.reputation += activeJob.ReputationReward;
            SetPanel(CareerPanel.Settlement);
            PlaySound(Sound.Payment, .49f);
            SaveCareer();
        }

        private void DrawCareer()
        {
            if (progress == null)
                return;

            if (panel == CareerPanel.None)
            {
                DrawCareerHud();
                return;
            }

            DrawDevice();
        }

        private void DrawCareerHud()
        {
            float top = activeJob == null || onHighRiseRoof ? 16 : 158;
            string location = activeJob?.Name ?? "Workshop";
            GUI.Box(new Rect(16, top, 378, 59), GUIContent.none);
            GUI.Label(new Rect(28, top + 6, 350, 22), $"{location}   /   ${progress.money}   /   Reputation {progress.reputation}");
            int dock = onHighRiseRoof ? NearbyRoofDock() : -1;
            string controls = activeJob == null
                ? (AtComputer() ? "E  Upgrade computer    /    Tab  Find jobs" : "Tab  Find jobs    /    Look at the computer and press E")
                : onHighRiseRoof ? (dock >= 0 ? $"E  Board lift at facade {dock + 1}" : "Walk to a yellow lift boarding point")
                : activeJob.Site == Site.HighRise && AtHighRiseDock ? "E  Step onto roof    /    S  Descend"
                : activeJob.Site == Site.HighRise ? $"Facade {highRiseFace + 1}/4  |  W/S height  |  A/D slide  |  Switch at roof"
                : lift == null ? "Tab  Call customer when all windows are clean" : "W/S  Lift up/down    /    A/D  Slide    /    Tab  Phone";
            GUI.Label(new Rect(28, top + 30, 360, 22), controls);

            if (activeJob == null && Cursor.lockState == CursorLockMode.Locked)
            {
                float x = Screen.width * .5f;
                float y = Screen.height * .5f;
                GUI.DrawTexture(new Rect(x - 3, y, 7, 1), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x, y - 3, 1, 7), Texture2D.whiteTexture);
            }
        }

    }
}
