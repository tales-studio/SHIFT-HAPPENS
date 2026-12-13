using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

// Genera las sombras de todas las paredes de la escena a partir de la forma de colisión
// de sus tiles. Volver a ejecutarlo tras cambiar el mapa: sustituye el objeto "WallShadows".
//
// - Pared con cara (colisión de media altura): la sombra va en su borde superior y lleva
//   una WallBehindZone para cuando Ramón se mete detrás.
// - Remate fino y pared lateral: la sombra ocupa la franja de pared.
public static class WallShadowBuilder
{
    private const string RootName = "WallShadows";
    private const string IgnoredTilemap = "Floor";
    private const float Cell = 8f;
    private const float TopLine = 0.1f;    // medio grosor de la sombra de una pared con cara
    private const float ZoneMargin = 0.3f; // cuánto sube la zona por encima de la pared

    [MenuItem("Tools/Shift Happens/Generar sombras de paredes")]
    public static void Build()
    {
        var faces = new List<Rect>();
        var thins = new List<Rect>();
        var sides = new List<Rect>();

        foreach (Tilemap tilemap in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            if (tilemap.name != IgnoredTilemap) Collect(tilemap, faces, thins, sides);
        }

        faces = Merge(faces, true);
        // El remate que queda justo encima de una cara no lleva sombra: la luz de detrás pasa por ahí
        thins.RemoveAll(thin => faces.Any(face =>
            Mathf.Abs(thin.yMin - face.yMax) < 1.1f && thin.center.x > face.xMin && thin.center.x < face.xMax));
        thins = Merge(thins, true);
        sides = Merge(sides, false);

        GameObject old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, RootName);

        foreach (Rect face in faces)
        {
            GameObject wall = AddCaster(root, "Face", Rect.MinMaxRect(face.xMin, face.yMax - TopLine, face.xMax, face.yMax + TopLine));
            wall.layer = LayerMask.NameToLayer("Ignore Raycast");

            BoxCollider2D zone = wall.AddComponent<BoxCollider2D>();
            zone.isTrigger = true;
            float top = face.yMax + ZoneMargin;
            zone.size = new Vector2(face.width, top - face.yMin);
            zone.offset = new Vector2(0f, (face.yMin + top) * 0.5f - wall.transform.position.y);
            wall.AddComponent<WallBehindZone>();
        }
        foreach (Rect thin in thins) AddCaster(root, "Thin", thin);
        foreach (Rect side in sides) AddCaster(root, "Side", side);

        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log($"Sombras de paredes: {faces.Count} con cara, {thins.Count} remates y {sides.Count} laterales.", root);
    }

    // Cada pared se guarda como el rectángulo del mundo que interesa
    // (en las paredes con cara: desde el borde de la colisión hasta arriba del tile)
    private static void Collect(Tilemap tilemap, List<Rect> faces, List<Rect> thins, List<Rect> sides)
    {
        var points = new List<Vector2>();
        foreach (Vector3Int cell in tilemap.cellBounds.allPositionsWithin)
        {
            Sprite sprite = tilemap.GetSprite(cell);
            if (sprite == null || sprite.GetPhysicsShapeCount() == 0 || sprite.name == "Background") continue;

            sprite.GetPhysicsShape(0, points);
            Matrix4x4 matrix = tilemap.GetTransformMatrix(cell);
            Vector3 pivot = tilemap.transform.TransformPoint(tilemap.CellToLocalInterpolated(cell + tilemap.tileAnchor));
            float left = -Cell * 0.5f, right = Cell * 0.5f;

            Rect World(float xMin, float yMin, float xMax, float yMax)
            {
                Vector3 a = pivot + matrix.MultiplyPoint3x4(new Vector3(xMin, yMin));
                Vector3 b = pivot + matrix.MultiplyPoint3x4(new Vector3(xMax, yMax));
                return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }

            // Pared con cara: la colisión llega a media altura en el borde izquierdo
            Vector2 faceCorner = points.FirstOrDefault(p => p.x < left + 0.1f && p.y > 3f && p.y < 4f);
            if (faceCorner.y > 0f) faces.Add(World(left, faceCorner.y, right, Cell));

            // Remate fino en el borde inferior
            if (points.Any(p => p.x < left + 0.1f && Mathf.Abs(p.y - 1f) < 0.1f)) thins.Add(World(left, 0f, right, 1f));

            // Pared lateral pegada al borde derecho (las puertas no la tienen)
            var inner = points.Where(p => p.x > 2.5f && p.x < 2.8f && p.y > 3.9f).ToList();
            if (inner.Count > 0) sides.Add(World(inner[0].x, 0f, right, inner.Max(p => p.y)));
        }
    }

    // Une los trozos seguidos para tener una sola sombra por tramo de pared
    private static List<Rect> Merge(List<Rect> rects, bool horizontal)
    {
        var result = new List<Rect>();
        var rows = rects.GroupBy(r => Mathf.RoundToInt((horizontal ? r.yMax : r.center.x) * 2f));
        foreach (var row in rows)
        {
            Rect? current = null;
            foreach (Rect r in row.OrderBy(r => horizontal ? r.xMin : r.yMin))
            {
                if (current == null) { current = r; continue; }

                Rect c = current.Value;
                bool touches = horizontal ? r.xMin <= c.xMax + 0.1f : r.yMin <= c.yMax + 0.1f;
                if (touches)
                {
                    current = Rect.MinMaxRect(Mathf.Min(c.xMin, r.xMin), Mathf.Min(c.yMin, r.yMin),
                                              Mathf.Max(c.xMax, r.xMax), Mathf.Max(c.yMax, r.yMax));
                }
                else
                {
                    result.Add(c);
                    current = r;
                }
            }
            if (current != null) result.Add(current.Value);
        }
        return result;
    }

    private static GameObject AddCaster(GameObject root, string kind, Rect rect)
    {
        var wall = new GameObject($"{kind} ({rect.center.x:0},{rect.center.y:0})");
        wall.transform.SetParent(root.transform);
        wall.transform.position = rect.center;

        ShadowCaster2D caster = wall.AddComponent<ShadowCaster2D>();
        float x = rect.width * 0.5f, y = rect.height * 0.5f;
        Vector3[] path = { new Vector3(-x, -y), new Vector3(x, -y), new Vector3(x, y), new Vector3(-x, y) };

        var serialized = new SerializedObject(caster);
        serialized.FindProperty("m_ShadowCastingSource").intValue = 1; // forma propia
        SerializedProperty shape = serialized.FindProperty("m_ShapePath");
        shape.arraySize = path.Length;
        for (int i = 0; i < path.Length; i++) shape.GetArrayElementAtIndex(i).vector3Value = path[i];
        serialized.FindProperty("m_ShapePathHash").intValue = rect.GetHashCode();
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return wall;
    }
}
