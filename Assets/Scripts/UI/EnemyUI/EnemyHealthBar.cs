using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class EnemyHealthBar : MaskableGraphic
{
    [SerializeField] private Color border = new Color32(125, 101, 91, 255);
    [SerializeField] private Color track = new Color32(36, 28, 35, 255);
    [SerializeField] private Color fill = new Color32(163, 50, 58, 255);
    [SerializeField, Min(0f)] private float duration = 0.18f;

    private float _displayed = 1f;
    private float _start;
    private float _target = -1f;
    private float _elapsed;

    public void SetHealth(int current, int maximum)
    {
        float fraction = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
        if (fraction == _target) return;

        if (_target < 0f || fraction >= _displayed)
        {
            _displayed = fraction;
            SetVerticesDirty();
        }

        _start = _displayed;
        _target = fraction;
        _elapsed = 0f;
    }

    private void Update()
    {
        if (_target < 0f || _displayed == _target) return;

        _elapsed += Time.deltaTime;
        var options = GameManager.Instance?.OptionsManager;
        _displayed = duration <= _elapsed || (options != null && options.GetReduceMotion())
            ? _target
            : Mathf.SmoothStep(_start, _target, _elapsed / duration);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var bounds = rectTransform.rect;
        AddPill(mesh, bounds, border);
        float inset = bounds.height * 0.06f;
        bounds = Rect.MinMaxRect(bounds.xMin + inset, bounds.yMin + inset,
            bounds.xMax - inset, bounds.yMax - inset);
        AddPill(mesh, bounds, track);
        bounds.width *= _displayed;
        AddPill(mesh, bounds, fill);
    }

    // Two semicircles joined by straight edges. Narrow fills shrink the end caps.
    private static void AddPill(VertexHelper mesh, Rect bounds, Color32 tint)
    {
        if (bounds.width <= 0f || bounds.height <= 0f) return;
        const int segments = 12;
        int center = mesh.currentVertCount;
        mesh.AddVert(bounds.center, tint, Vector2.zero);
        float rx = Mathf.Min(bounds.width, bounds.height) * 0.5f;
        float ry = bounds.height * 0.5f;
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? bounds.xMin + rx : bounds.xMax - rx;
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.PI * (side + (float)i / segments);
                var point = new Vector2(x - rx * Mathf.Sin(angle), bounds.center.y - ry * Mathf.Cos(angle));
                int index = mesh.currentVertCount;
                mesh.AddVert(point, tint, Vector2.zero);
                if (index > center + 1) mesh.AddTriangle(center, index - 1, index);
            }
        }
        mesh.AddTriangle(center, mesh.currentVertCount - 1, center + 1);
    }
}
