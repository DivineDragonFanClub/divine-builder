using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DivineDragon.PreFlightCheck.Rules
{
    public class UBodyOutlineVertexColorsRule : BuildRule
    {
        public override string Name => "uBody Outline Vertex Colors";
        public override string Description => "Reports outlined costume meshes without vertex colors.";
        public override IssueSeverity DefaultSeverity => IssueSeverity.Info;
        public override bool CanAutoFix => false;

        public override bool AppliesTo(string assetPath, Object asset)
        {
            return asset is GameObject && BodyPathUtility.GetPrefabBodyType(assetPath) == "uBody";
        }

        public override List<BuildIssue> Validate(string assetPath, Object asset)
        {
            var issues = new List<BuildIssue>();
            if (!AppliesTo(assetPath, asset))
                return issues;

            var prefab = (GameObject)asset;
            var reported = new HashSet<Mesh>();
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly
                    || renderer.name.StartsWith("ShadowMesh", StringComparison.Ordinal))
                    continue;

                var mesh = BodyMeshUtility.GetSharedMesh(renderer);
                if (mesh == null || mesh.vertexCount == 0 || mesh.subMeshCount == 0 || mesh.HasVertexAttribute(VertexAttribute.Color))
                    continue;

                if (!Array.Exists(renderer.sharedMaterials, HasOutline) || !reported.Add(mesh))
                    continue;

                issues.Add(new BuildIssue(assetPath,
                    $"Mesh '{mesh.name}' has no vertex colors. If its outlines look too thick in Engage, " +
                    "use the red vertex-color channel to adjust their width.", prefab, DefaultSeverity, this, renderer)
                {
                    Targets = new List<IssueTarget>
                    {
                        new IssueTarget(mesh.name, mesh),
                        new IssueTarget(renderer.name, renderer)
                    }
                });
            }
            return issues;
        }

        private static bool HasOutline(Material material)
        {
            if (material == null || material.shader == null || material.shader.name != "CustomRP/Chara/CharaStandard")
                return false;

            // Engage's Outline vertex pass scales normal extrusion by COLOR.r and both outline scales.
            return material.GetShaderPassEnabled("Outline")
                && (!material.HasProperty("_DisableOutline") || material.GetFloat("_DisableOutline") <= 0f)
                && (!material.HasProperty("_OutlineScale") || material.GetFloat("_OutlineScale") != 0f)
                && (!material.HasProperty("_OutlineGameScale") || material.GetFloat("_OutlineGameScale") != 0f);
        }

        public override bool AutoFix(BuildIssue issue) => false;
    }
}
