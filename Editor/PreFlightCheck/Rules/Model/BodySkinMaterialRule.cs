using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DivineDragon.PreFlightCheck.Rules
{
    public class BodySkinMaterialRule : BuildRule
    {
        public override string Name => "Body Skin Tint";
        public override string Description => "Checks whether Engage can apply a character's skin color to a uBody or oBody material.";
        public override IssueSeverity DefaultSeverity => IssueSeverity.Warning;
        public override bool CanAutoFix => false;

        public override bool AppliesTo(string assetPath, Object asset)
        {
            return asset is GameObject && BodyPathUtility.GetPrefabBodyType(assetPath) != null;
        }

        public override List<BuildIssue> Validate(string assetPath, Object asset)
        {
            var issues = new List<BuildIssue>();
            string bodyType = BodyPathUtility.GetPrefabBodyType(assetPath);
            if (!(asset is GameObject prefab) || bodyType == null)
                return issues;

            // Combat.CharacterAppearance.ModifyColors and App.UnitModel.CommitColor
            // both accept MtSkin plus a model-specific prefix, and write different properties.
            bool isMapBody = bodyType == "oBody";
            string alternatePrefix = isMapBody ? "MtoSkin" : "MtuSkin";
            string colorProperty = isMapBody ? "_Color" : "_BaseColor";
            var seen = new HashSet<Material>();

            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(includeInactive: !isMapBody))
            {
                if (!isMapBody && renderer is ParticleSystemRenderer)
                    continue;

                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !seen.Add(material) || !LooksLikeSkin(material))
                        continue;

                    bool validName = material.name.StartsWith("MtSkin", StringComparison.Ordinal)
                        || material.name.StartsWith(alternatePrefix, StringComparison.Ordinal);
                    bool hasColor = material.HasProperty(colorProperty);
                    if (validName && hasColor)
                        continue;

                    var fixes = new List<string>(2);
                    if (!validName)
                        fixes.Add($"Start the material name with 'MtSkin' or '{alternatePrefix}' (case-sensitive).");
                    if (!hasColor)
                        fixes.Add($"Use a shader that exposes '{colorProperty}'.");

                    issues.Add(new BuildIssue(assetPath,
                        $"Engage cannot apply the {bodyType} skin tint to '{material.name}' on '{renderer.name}'. " +
                        string.Join(" ", fixes), prefab, DefaultSeverity, this, material)
                    {
                        Targets = new List<IssueTarget>
                        {
                            new IssueTarget(material.name, material),
                            new IssueTarget(renderer.name, renderer)
                        }
                    });
                }
            }

            return issues;
        }

        private static bool LooksLikeSkin(Material material)
        {
            // The tutorial's shorts use "Skin", and the shipped Thr1AF_c000_Skin
            // renderer uses MtDress. Both can be ordinary clothing materials.
            return material.name.StartsWith("MtSkin", StringComparison.OrdinalIgnoreCase)
                || material.name.StartsWith("MtuSkin", StringComparison.OrdinalIgnoreCase)
                || material.name.StartsWith("MtoSkin", StringComparison.OrdinalIgnoreCase)
                || (material.HasProperty("_S_Key_StandardSkin") && material.GetFloat("_S_Key_StandardSkin") > 0f);
        }

        public override bool AutoFix(BuildIssue issue) => false;
    }
}
