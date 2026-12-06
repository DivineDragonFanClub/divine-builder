using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DivineDragon.PreFlightCheck.Rules
{
    public class UBodyShadowMeshRule : BuildRule
    {
        public override string Name => "uBody Shadow Mesh";
        public override string Description => "Reports uBody prefabs without an assigned shadow mesh.";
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
            foreach (var renderer in prefab.GetComponentsInChildren<Renderer>(true))
            {
                // Engage's CharacterBuilder recognizes shadow renderers by this prefix.
                if (!renderer.name.StartsWith("ShadowMesh", StringComparison.Ordinal))
                    continue;

                if (BodyMeshUtility.GetSharedMesh(renderer) != null)
                    return issues;
            }

            issues.Add(new BuildIssue(assetPath,
                "The game's base body casts its own shadow. If parts of your costume stick out, like a cape, " +
                "consider adding a ShadowMesh for more accurate shadows.",
                prefab, DefaultSeverity, this));
            return issues;
        }

        public override bool AutoFix(BuildIssue issue) => false;
    }
}
