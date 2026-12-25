using UnityEngine;

/// <summary>Puts a UI element over a point in the world, whatever mode its canvas renders in.</summary>
public static class WorldAnchor
{
    /// <returns>False when the point is behind the camera; the element is not moved then.</returns>
    public static bool Place(Transform element, Vector3 worldPoint)
    {
        Camera view = Camera.main;
        Vector3 screen = view.WorldToScreenPoint(worldPoint);
        if (screen.z <= 0f) return false;

        Canvas canvas = element.GetComponentInParent<Canvas>(true).rootCanvas;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)canvas.transform, screen, uiCamera, out Vector3 at);
        element.position = at;
        return true;
    }
}
