using System.Collections.Generic;
using UnityEngine;

public class ArcRenderer : MonoBehaviour
{
    public GameObject arrowPrefab;
    public GameObject dotPrefab;
    
    public int poolSize = 50;
    
    private readonly List<GameObject> _dotPool = new();
    
    private RectTransform _arrowInstance;
    
    private const int CurveSegments = 48;
    
    private readonly float[] _distances = new float[CurveSegments + 1];
    
    private Canvas _rootCanvas;

    [Min(1f)] public float spacing = 50f; // Root canvas units, before display scaling.
    public float arrowAngleAdjustment;

    private static int _activeArcs;
    public static bool IsTargeting => _activeArcs > 0;
    public static event System.Action TargetingChanged;

    private void OnEnable()
    {
        _activeArcs++;
        if (_activeArcs == 1) TargetingChanged?.Invoke();
    }

    private void OnDisable()
    {
        _activeArcs--;
        if (_activeArcs == 0) TargetingChanged?.Invoke();
    }

    private void Start()
    {
        _rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
        _arrowInstance = Instantiate(arrowPrefab, transform).GetComponent<RectTransform>();
        InitializeDotPool(poolSize);
    }

    private void LateUpdate()
    {
        var start = transform.position;
        var end = Input.mousePosition;
        end.z = start.z;
        var middle = CalculateMidPoint(start, end);

        UpdateArc(start, middle, end);
        PositionAndRotateArrow(middle, end);
    }

    private void UpdateArc(Vector3 start, Vector3 middle, Vector3 end)
    {
        // Equal steps in Bezier time produce uneven spacing. Measure the curve once
        // and walk forward through those samples as we place each dot.
        var previous = start;
        for (int i = 1; i <= CurveSegments; i++)
        {
            var point = QuadraticBezierPoint(start, middle, end, i / (float)CurveSegments);
            _distances[i] = _distances[i - 1] + Vector3.Distance(previous, point);
            previous = point;
        }

        var step = Mathf.Max(1f, spacing * _rootCanvas.scaleFactor);
        // The arrow is pivoted at its tip. Leave half a step behind its tail.
        var arrowWidth = _arrowInstance.TransformVector(Vector3.right * _arrowInstance.rect.width).magnitude;
        var usableLength = _distances[CurveSegments] - arrowWidth - step * 0.5f;
        var count = usableLength < 0f ? 0 : Mathf.RoundToInt(usableLength / step) + 1;
        count = Mathf.Min(count, _dotPool.Count);

        var segment = 1;
        
        for (var i = 0; i < _dotPool.Count; i++)
        {
            var dot = _dotPool[i];
            
            var show = i < count;
            
            if (show)
            {
                var distance = count == 1 ? usableLength : usableLength * i / (count - 1);
                
                while (segment < CurveSegments && _distances[segment] < distance) segment++;
                
                var fraction = Mathf.InverseLerp(_distances[segment - 1], _distances[segment], distance);
                var time = (segment - 1 + fraction) / CurveSegments;
                
                dot.transform.position = QuadraticBezierPoint(start, middle, end, time);
            }

            if (dot.activeSelf != show) dot.SetActive(show);
        }
    }

    private void PositionAndRotateArrow(Vector3 middle, Vector3 end)
    {
        _arrowInstance.position = end;
        // Use the curve's end tangent, even when the arc is too short for dots.
        // The prefab's angle adjustment expects the direction back along the curve.
        var direction = middle - end;
        if (direction.sqrMagnitude == 0f) return;

        var angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        _arrowInstance.rotation = Quaternion.AngleAxis(angle + arrowAngleAdjustment, Vector3.forward);
    }

    private static Vector3 CalculateMidPoint(Vector3 start, Vector3 end)
    {
        var midPoint = (start + end) / 2;
        var arcHeight = Vector3.Distance(start, end) / 3f;
        midPoint.y += arcHeight;
        return midPoint;
    }

    private static Vector3 QuadraticBezierPoint(Vector3 start, Vector3 control, Vector3 end, float t)
    {
        var u = 1 - t;
        var tt = t * t;
        var uu = u * u;
        
        var point = uu * start;
        point += 2 * u * t * control;
        point += tt * end;
        return point;
    }

    private void InitializeDotPool(int count)
    {
        for (var i = 0; i < count; i++)
        {
            var dot = Instantiate(
                dotPrefab,                  // Create dotPrefab
                Vector3.zero,               // At local position (0,0,0)
                Quaternion.identity,        // With no rotation
                transform);                 // As a child of THIS object
            dot.SetActive(false);
            _dotPool.Add(dot);
        }
    }
}
