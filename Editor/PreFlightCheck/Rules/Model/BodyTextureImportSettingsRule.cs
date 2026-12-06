using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DivineDragon.PreFlightCheck.Rules
{
    public class BodyTextureImportSettingsRule : BuildRule
    {
        private const string CharaStandard = "CustomRP/Chara/CharaStandard";
        private const string CharaBmap = "CustomRP/Chara/CharaBmap";
        private const string MultiMap = "_MultiMap";
        private const string NormalMap = "_BumpMap";

        // One rule instance is created per scan. A texture shared by several costumes
        // needs one importer change, but each slot has its own requirement.
        private readonly HashSet<(Texture, string)> checkedSlots = new HashSet<(Texture, string)>();

        public override string Name => "Character Texture Import Settings";
        public override string Description => "Checks the import settings of assigned Engage multi maps and enabled normal maps.";
        public override IssueSeverity DefaultSeverity => IssueSeverity.Warning;
        public override bool CanAutoFix => false;

        public override bool AppliesTo(string assetPath, Object asset)
        {
            return asset is GameObject && !string.IsNullOrEmpty(assetPath)
                && assetPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
        }

        public override List<BuildIssue> Validate(string assetPath, Object asset)
        {
            var issues = new List<BuildIssue>();
            if (!AppliesTo(assetPath, asset))
                return issues;

            foreach (var renderer in ((GameObject)asset).GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || material.shader == null)
                        continue;

                    string shaderName = material.shader.name;
                    if (shaderName != CharaStandard && shaderName != CharaBmap)
                        continue;

                    CheckTexture(material, MultiMap, issues);
                    if (shaderName == CharaStandard && material.IsKeywordEnabled("_NORMALMAP"))
                        CheckTexture(material, NormalMap, issues);
                }
            }
            return issues;
        }

        private void CheckTexture(Material material, string slot, List<BuildIssue> issues)
        {
            if (!material.HasProperty(slot))
                return;

            var texture = material.GetTexture(slot);
            if (texture == null || !checkedSlots.Add((texture, slot)))
                return;

            string texturePath = AssetDatabase.GetAssetPath(texture);
            if (string.IsNullOrEmpty(texturePath) || !(AssetImporter.GetAtPath(texturePath) is TextureImporter importer))
                return;

            string message;
            if (slot == MultiMap)
            {
                if (!importer.sRGBTexture)
                    return;
                message = $"Multi map '{texture.name}' on '{material.name}' has sRGB enabled. " +
                    "Turn off sRGB (Color Texture) to preserve the packed channel values.";
            }
            else
            {
                if (importer.textureType == TextureImporterType.NormalMap)
                    return;
                message = $"Normal map '{texture.name}' on '{material.name}' is imported as {importer.textureType}. " +
                    "Set Texture Type to Normal map so Engage reads the surface normals correctly.";
            }

            issues.Add(new BuildIssue(texturePath, message, texture, DefaultSeverity, this)
            {
                Targets = new List<IssueTarget>
                {
                    new IssueTarget(texture.name, texture, "Open the texture import settings"),
                    new IssueTarget(material.name, material)
                }
            });
        }

        public override bool AutoFix(BuildIssue issue) => false;
    }
}
