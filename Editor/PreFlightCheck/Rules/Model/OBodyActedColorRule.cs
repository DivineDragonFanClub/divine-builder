using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace DivineDragon.PreFlightCheck.Rules
{
    public class OBodyActedColorRule : BuildRule
    {
        public override string Name => "oBody End-of-Turn Color";
        public override string Description => "Checks whether a map costume uses CharaBmap for Engage's end-of-turn grey effect.";
        public override IssueSeverity DefaultSeverity => IssueSeverity.Info;
        public override bool CanAutoFix => false;

        public override bool AppliesTo(string assetPath, Object asset)
        {
            return asset is GameObject && BodyPathUtility.GetPrefabBodyType(assetPath) == "oBody";
        }

        public override List<BuildIssue> Validate(string assetPath, Object asset)
        {
            var issues = new List<BuildIssue>();
            if (!AppliesTo(assetPath, asset))
                return issues;

            var prefab = (GameObject)asset;
            bool hasCostumeMaterial = false;
            // UnitModel collects active descendants and controls renderer.enabled itself.
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>())
            {
                if (renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
                    continue;

                var mesh = BodyMeshUtility.GetSharedMesh(renderer);
                if (mesh == null || mesh.vertexCount == 0 || mesh.subMeshCount == 0)
                    continue;

                foreach (var material in renderer.sharedMaterials)
                {
                    var shader = material != null ? material.shader : null;
                    if (shader == null || shader.name == "CustomRP/Shadow")
                        continue;

                    if (shader.name == "CustomRP/Chara/CharaBmap")
                        return issues;

                    hasCostumeMaterial = true;
                }
            }

            if (hasCostumeMaterial)
            {
                issues.Add(new BuildIssue(assetPath,
                    "This map costume will stay in full color after the unit acts. " +
                    "Use CharaBmap if you want it to turn grey.",
                    prefab, DefaultSeverity, this));
            }
            return issues;
        }

        public override bool AutoFix(BuildIssue issue) => false;
    }
}
