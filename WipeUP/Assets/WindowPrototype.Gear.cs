using UnityEngine;

namespace WipeUp
{
    public sealed partial class WindowPrototype
    {
        private const int MaxUpgradeLevel = 3;
        private static readonly Vector3 SprayerRestPosition = new Vector3(.24f, -.22f, .52f);
        private static readonly Quaternion SprayerRestRotation = Quaternion.Euler(-12, -16, -13);

        private readonly struct Gear
        {
            public readonly string Name;
            public readonly string Feature;
            public readonly Vector2 RadiusMeters;

            public Gear(string name, string feature, float radiusXMeters, float radiusYMeters)
            {
                Name = name;
                Feature = feature;
                RadiusMeters = new Vector2(radiusXMeters, radiusYMeters);
            }
        }

        // Rows follow CleaningTool. Columns retain the tiers already stored in career saves.
        private static readonly Gear[,] GearCatalog =
        {
            {
                new Gear("Trigger Foam Bottle", "Round spray", 0.144f, 0.145f),
                new Gear("Wide-Fan Work Sprayer", "Wide fan nozzle", 0.240f, 0.150f),
                new Gear("Pump-Tank Foamer", "Tank and extended spray head", 0.410f, 0.205f),
                new Gear("Twin-Jet Foamer", "Dual overlapping spray jets", 0.680f, 0.290f)
            },
            {
                new Gear("Hand Squeegee", "Short rubber blade", 0.096f, 0.038f),
                new Gear("Wide-Channel Squeegee", "Wider aluminum channel", 0.160f, 0.042f),
                new Gear("Pivot-Head Squeegee", "Wide head with reinforced grip", 0.260f, 0.058f),
                new Gear("Dual-Blade Squeegee", "Two blades on an extra-wide head", 0.430f, 0.085f)
            },
            {
                new Gear("Polish Mister", "Round mist", 0.154f, 0.156f),
                new Gear("Fan Polish Sprayer", "Flat mist nozzle", 0.250f, 0.155f),
                new Gear("Pressure Polish Sprayer", "Extended head and wider mist", 0.430f, 0.219f),
                new Gear("Twin-Nozzle Polisher", "Two overlapping mist nozzles", 0.710f, 0.310f)
            },
            {
                new Gear("Folded Dry Cloth", "Hand-folded finishing cloth", 0.107f, 0.081f),
                new Gear("Microfiber Pad", "Broad rectangular pad", 0.170f, 0.108f),
                new Gear("Handled Buffing Pad", "Large pad with a raised grip", 0.280f, 0.155f),
                new Gear("Twin-Pad Finisher", "Two pads on a rigid holder", 0.460f, 0.225f)
            }
        };

        private readonly Transform[,] gearModels = new Transform[4, MaxUpgradeLevel + 1];
        private readonly (Vector3 left, Vector3 right)[,] sprayMuzzles = new (Vector3, Vector3)[4, MaxUpgradeLevel + 1];

        private Gear EquippedGear(int tool) => GearCatalog[tool, EquippedTier(tool)];

        private int EquippedTier(int tool) => Mathf.Clamp(progress.upgrades[tool], 0, MaxUpgradeLevel);

        private void BuildTools()
        {
            Material pale = SurfaceMaterial(Surface.Plastic, new Color32(246, 232, 203, 255), .22f);
            Material rubber = SurfaceMaterial(Surface.Rubber, new Color32(44, 70, 72, 255), .14f);
            Material housing = SurfaceMaterial(Surface.Plastic, new Color32(37, 57, 61, 255), .16f);
            Material metal = SurfaceMaterial(Surface.Metal, new Color32(175, 190, 194, 255), .28f);
            Material cloth = SurfaceMaterial(Surface.Fabric, new Color32(241, 194, 94, 255), .16f);
            Material foamTank = SurfaceMaterial(Surface.Plastic, new Color32(106, 196, 181, 255), .22f);
            Material polishTank = SurfaceMaterial(Surface.Plastic, new Color32(173, 132, 209, 255), .22f);

            for (int tool = 0; tool < tools.Length; tool++)
            {
                for (int tier = 0; tier <= MaxUpgradeLevel; tier++)
                {
                    Gear gear = GearCatalog[tool, tier];
                    Transform model = new GameObject(gear.Name).transform;
                    model.gameObject.SetActive(false);
                    gearModels[tool, tier] = model;
                    if ((CleaningTool)tool is CleaningTool.Foam or CleaningTool.Polish)
                    {
                        model.SetParent(eyes.transform, false);
                        model.SetLocalPositionAndRotation(SprayerRestPosition, SprayerRestRotation);
                        sprayMuzzles[tool, tier] = BuildSprayer(model, tier,
                            tool == (int)CleaningTool.Foam ? foamTank : polishTank, housing, pale, metal);
                    }
                    else
                    {
                        model.SetParent(transform, false);
                        if (tool == (int)CleaningTool.Squeegee)
                            BuildSqueegee(model, tier, gear.RadiusMeters.x, rubber, metal, pale);
                        else
                            BuildFinisher(model, tier, gear.RadiusMeters, cloth, housing, metal);
                    }
                }

                tools[tool] = gearModels[tool, EquippedTier(tool)];
            }
        }

        private (Vector3 left, Vector3 right) BuildSprayer(Transform model, int tier, Material tank,
            Material housing, Material label, Material metal)
        {
            float tankWidth = .09f + .018f * tier;
            float tankHeight = .15f + .025f * tier;
            Box(model, "Solution tank", new Vector3(0, .05f - tankHeight / 2, 0),
                new Vector3(tankWidth, tankHeight, .075f + .016f * tier), tank);
            Box(model, "Tank label", new Vector3(0, -.037f, -.04f - .008f * tier),
                new Vector3(tankWidth * .72f, .058f, .008f), label);
            Box(model, "Grip and valve body", new Vector3(0, .069f, .007f), new Vector3(.068f, .042f, .092f), housing);
            Box(model, "Trigger", new Vector3(0, .038f, .058f), new Vector3(.027f, .047f, .026f), label);

            if (tier == 0)
            {
                Box(model, "Round outlet", new Vector3(0, .071f, .059f), new Vector3(.042f, .03f, .027f), housing);
                Vector3 muzzle = new Vector3(0, .071f, .075f);
                return (muzzle, muzzle);
            }

            float nozzleLength = tier == 1 ? .085f : .17f;
            Box(model, "Spray barrel", new Vector3(0, .073f, .05f + nozzleLength / 2),
                new Vector3(.035f, .032f, nozzleLength), metal);
            float tip = .055f + nozzleLength;
            Box(model, "Fan nozzle", new Vector3(0, .073f, tip),
                new Vector3(tier == 3 ? .14f : .087f, .026f, .035f), housing);

            if (tier >= 2)
            {
                Box(model, "Pressure gauge", new Vector3(0, .103f, .012f), new Vector3(.045f, .026f, .037f), label);
                Box(model, "Pump grip", new Vector3(0, -.106f, -.009f), new Vector3(.052f, .11f, .051f), housing);
            }

            if (tier == 3)
            {
                foreach (float side in new[] { -.043f, .043f })
                    Box(model, "Fan jet", new Vector3(side, .073f, tip + .024f), new Vector3(.04f, .019f, .025f), metal);

                return (new Vector3(-.043f, .073f, tip + .039f), new Vector3(.043f, .073f, tip + .039f));
            }

            Vector3 fanOutlet = new Vector3(0, .073f, tip + .02f);
            return (fanOutlet, fanOutlet);
        }

        private void BuildSqueegee(Transform model, int tier, float radius, Material rubber, Material metal, Material grip)
        {
            float width = radius * 2f;
            Box(model, "Rubber blade", Vector3.zero, new Vector3(width, .027f, .028f), rubber);
            Box(model, "Blade channel", new Vector3(0, -.027f, -.016f),
                new Vector3(width * .93f, .026f, .035f), tier == 0 ? grip : metal);
            Box(model, "Handle", new Vector3(.018f, -.109f, -.075f),
                new Vector3(.043f + .008f * tier, .19f, .046f), grip)
                .transform.localRotation = Quaternion.Euler(35, 0, 12);
            if (tier >= 2)
                Box(model, "Head pivot", new Vector3(0, -.043f, -.044f), new Vector3(.097f, .057f, .053f), metal);
            if (tier == 3)
                Box(model, "Second blade", new Vector3(0, -.065f, 0), new Vector3(width, .022f, .023f), rubber);
        }

        private void BuildFinisher(Transform model, int tier, Vector2 radius, Material cloth, Material backing, Material metal)
        {
            float width = radius.x * 2f;
            float height = radius.y * 2f;
            if (tier == 3)
            {
                float padWidth = (width - .016f) / 2f;
                foreach (float side in new[] { -1f, 1f })
                    Box(model, "Microfiber pad", Vector3.right * (side * (padWidth + .016f) / 2f),
                        new Vector3(padWidth, height, .041f), cloth);
            }
            else
            {
                Box(model, "Microfiber surface", Vector3.zero, new Vector3(width, height, .041f), cloth);
            }

            if (tier == 0)
            {
                Box(model, "Cloth fold", new Vector3(.022f, -.021f, -.026f),
                    new Vector3(width * .74f, height * .79f, .023f), cloth).transform.localRotation = Quaternion.Euler(0, 0, -11);
                return;
            }

            Box(model, "Pad backing", new Vector3(0, 0, -.037f), new Vector3(width * .94f, height * .89f, .034f), backing);
            if (tier >= 2)
                Box(model, "Raised grip", new Vector3(0, -.025f, -.087f), new Vector3(.133f, .065f, .072f), metal);
        }

        private void EquipPurchasedGear(int tool)
        {
            tools[tool].gameObject.SetActive(false);
            tools[tool] = gearModels[tool, EquippedTier(tool)];
            strokeWindow = null;
        }
    }
}
