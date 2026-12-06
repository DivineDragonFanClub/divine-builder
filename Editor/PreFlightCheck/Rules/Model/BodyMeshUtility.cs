using UnityEngine;

namespace DivineDragon.PreFlightCheck.Rules
{
    internal static class BodyMeshUtility
    {
        internal static Mesh GetSharedMesh(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer skinned)
                return skinned.sharedMesh;

            if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter))
                return filter.sharedMesh;

            return null;
        }
    }
}
