using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShiftHappens.UI.Editor
{
    public static class RaycastTargetAuditor
    {
        private const string MenuPath = "Shift Happens/UI/Audit Raycast Targets";

        [MenuItem(MenuPath)]
        private static void AuditOpenSceneOrSelection()
        {
            List<Graphic> candidates = CollectCandidates();
            if (candidates.Count == 0)
            {
                Debug.Log("RaycastTargetAuditor: no suspicious decorative RaycastTargets found.");
                return;
            }

            foreach (Graphic graphic in candidates)
            {
                Debug.LogWarning(
                    $"RaycastTargetAuditor: '{GetHierarchyPath(graphic.transform)}' ({graphic.GetType().Name}) has raycastTarget enabled without an interactive handler.",
                    graphic);
            }

            Debug.LogWarning($"RaycastTargetAuditor: found {candidates.Count} candidate(s). Inspect console entries above to verify before disabling.");
        }

        private static List<Graphic> CollectCandidates()
        {
            List<Graphic> results = new List<Graphic>();
            Graphic[] graphics = Selection.gameObjects.Length > 0
                ? CollectFromSelection()
                : Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic == null || !graphic.raycastTarget) continue;
                if (IsLikelyInteractive(graphic)) continue;

                results.Add(graphic);
            }

            return results;
        }

        private static Graphic[] CollectFromSelection()
        {
            List<Graphic> collected = new List<Graphic>();
            foreach (GameObject root in Selection.gameObjects)
                collected.AddRange(root.GetComponentsInChildren<Graphic>(true));

            return collected.ToArray();
        }

        private static bool IsLikelyInteractive(Graphic graphic)
        {
            if (graphic.GetComponent<Selectable>() != null) return true;
            if (graphic.GetComponent<ScrollRect>() != null) return true;
            if (graphic.GetComponent<IPointerClickHandler>() != null) return true;
            if (graphic.GetComponent<IDragHandler>() != null) return true;

            Selectable parentSelectable = graphic.GetComponentInParent<Selectable>(true);
            if (parentSelectable != null && parentSelectable.targetGraphic == graphic) return true;

            if (parentSelectable is Slider slider && graphic.transform.parent == slider.transform) return true;

            ScrollRect scrollRect = graphic.GetComponentInParent<ScrollRect>(true);
            if (scrollRect != null && scrollRect.viewport == graphic.rectTransform) return true;

            if (graphic is Image)
            {
                IPointerClickHandler clickParent = graphic.GetComponentInParent<IPointerClickHandler>(true);
                if (clickParent != null && !(clickParent is Selectable)) return true;
            }

            return false;
        }

        private static string GetHierarchyPath(Transform target)
        {
            string path = target.name;
            Transform current = target.parent;
            while (current != null)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }

            return path;
        }
    }
}
