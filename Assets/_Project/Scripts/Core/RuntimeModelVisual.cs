using UnityEngine;

namespace BlindProtocol.Core
{
    /// <summary>Optional art layer for runtime-created interactables. Gameplay roots keep their colliders and IDs.</summary>
    internal static class RuntimeModelVisual
    {
        public static bool TryApply(GameObject gameplayRoot, string resourceName)
        {
            return TryAdd(gameplayRoot, resourceName, "Visual", .88f, true);
        }

        public static bool TryAdd(GameObject gameplayRoot, string resourceName, string visualName, float fitScale, bool hideRootRenderer)
        {
            GameObject source = Resources.Load<GameObject>("BlindProtocol/" + resourceName);
            if (source == null || gameplayRoot == null) return false;

            GameObject visual = Object.Instantiate(source, gameplayRoot.transform, false);
            visual.name = visualName;
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true)) collider.enabled = false;

            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Object.Destroy(visual);
                return false;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 target = gameplayRoot.transform.lossyScale * Mathf.Clamp(fitScale, .1f, 1.5f);
            Vector3 size = bounds.size;
            float fit = Mathf.Min(target.x / Mathf.Max(size.x, .001f),
                target.y / Mathf.Max(size.y, .001f), target.z / Mathf.Max(size.z, .001f));
            visual.transform.localScale = Vector3.one * fit;

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 desiredBottom = gameplayRoot.transform.position - gameplayRoot.transform.up * (target.y * .5f);
            Vector3 offset = gameplayRoot.transform.position - bounds.center;
            offset += gameplayRoot.transform.up * (desiredBottom.y - bounds.min.y);
            visual.transform.position += offset;

            if (hideRootRenderer)
            {
                Renderer rootRenderer = gameplayRoot.GetComponent<Renderer>();
                if (rootRenderer != null) rootRenderer.enabled = false;
            }
            return true;
        }
    }
}
