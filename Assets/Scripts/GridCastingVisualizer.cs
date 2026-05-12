using System;
using System.Collections.Generic;
using System.Linq;
using Commands;
using GridCasting;
using GridCasting.Executor;
using GridCasting.Models;
using GridCasting.Models.GridGraph;
using GridCasting.Transform;
using GridCasting.Transform.PathTransforms;
using GridCasting.Transform.PathValidators;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A visualizer class designed to render grid-based casting visuals using Unity's LineRenderer components.
/// </summary>
public class GridCastingVisualizer : MonoBehaviour
{
    [Header("Grid")]
    [SerializeField] private Rect gridSize = new(-10, -10, 20, 20);
    [SerializeField] private float sensitivity = 0.1f;
    
    [Header("Grid Points")]
    [SerializeField] private GameObject pointPrefab;
    [SerializeField] private GameObject linePrefab;
    [SerializeField] public float pointScale = 1;
    [SerializeField] public float gridScale = 1;
    
    [Header("Execution")]
    [SerializeField] private Gradient failureGradient;
    [SerializeField] private Gradient successGradient;
    
    [Header("Parameters")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private Transform pointRoot;
    [SerializeField] private Transform lineRoot;
    [SerializeField] private Camera camera;
    
    
    private readonly List<LineRenderer> lines = new();
    private GridCastingManager _gridCastingManager;
    private Vector2[] grid = {};
    
    private LineRenderer currentLine;
    private readonly List<Vector2> points = new();
    private Path path;
    private OverlapPreventionValidator _validator = new();
    

    private void Awake()
    {
        playerInput.actions["UI/Click"].performed += OnClick;
        playerInput.actions["UI/RightClick"].performed += OnRightClick;
        playerInput.actions["UI/Point"].performed += OnPointed;
        
        var graph = new GridGraph();
        InitializeGraphNodesAndEdges(graph);
        _gridCastingManager = new GridCastingManager(graph, sensitivity,
            new IPathTransform[] {
                new InversionSymmetryTransform(),
                new RotationSymmetryTransform(6),
                new MirrorSymmetryTransform()
            },
            new IPathValidator[]
            {
                new FoldPreventionValidator(),
                // _validator
            }
        );
        InitializeExecutor(_gridCastingManager.Executor);
        grid = _gridCastingManager.Resolver.GetGridPositions(gridSize);
        foreach (var val in grid)
        {
            var go = Instantiate(pointPrefab, pointRoot);
            go.transform.localPosition = new Vector3(val.x, val.y, 0) * gridScale;
            go.transform.localScale *= pointScale;
        }
    }

    private void OnCommandSuccess(Path obj)
    {
        Debug.Log($"Success Path: {obj.StartNode} - {string.Join(',', obj.Directions)}");
        currentLine.colorGradient = successGradient;
    }

    private void OnCommandFailed(Path obj)
    {
        Debug.Log($"Failure Path: {obj.StartNode} - {string.Join(',', obj.Directions)}");
        currentLine.colorGradient = failureGradient;
    }


    private void OnClick(InputAction.CallbackContext obj)
    {
        if (obj.ReadValueAsButton())
        {
            currentLine = lines.Count > 0 && lines[^1].positionCount < 2 ? lines[^1] : AddNewLine();
            points.Add(Vector2.zero);
        }
        else
        {
            var positions = points.ToArray()[..^1];
            var path = _gridCastingManager.Resolver.GetPath(positions);
            if (path is { Directions: { Length: > 0 } })
            {
                Debug.Log($"Ececution Path: {path.Value.StartNode} - {string.Join(',', path.Value.Directions)}");
                // _validator.PushPath();
                _gridCastingManager.Executor.Execute(path.Value);
                currentLine.positionCount = positions.Length;
                currentLine.SetPositions(positions
                    .Select(p => new Vector3(p.x, p.y, 0) * gridScale + lineRoot.localPosition)
                    .ToArray()
                );
            }
            else currentLine.positionCount = 0;
            
            points.Clear();
            currentLine = null;
        }
    }

    private void OnRightClick(InputAction.CallbackContext obj)
    {
        if (obj.ReadValueAsButton()) ClearLines();
    }

    private void OnPointed(InputAction.CallbackContext obj)
    {
        if (currentLine == null) return;
        var position = camera.ScreenToWorldPoint(obj.ReadValue<Vector2>()) / gridScale;
        var point = _gridCastingManager.Resolver.GetNearestNode(position);
        if (point.HasValue) position = point.Value;
        points[^1] = position;
        var path = _gridCastingManager.Resolver.GetPath(points.ToArray());
        if (point.HasValue && path != null) points.Add(position);
        currentLine.positionCount = points.Count;
        currentLine.SetPositions(points
            .Select(p => new Vector3(p.x, p.y, 0) * gridScale + lineRoot.localPosition)
            .ToArray()
        );
    }

    public LineRenderer AddNewLine()
    {
        var line = Instantiate(linePrefab, lineRoot);
        var lineRenderer = line.GetComponent<LineRenderer>();
        lines.Add(lineRenderer);
        return lineRenderer;
    }

    public void ClearLines()
    {
        foreach (var line in lines) Destroy(line.gameObject);
        lines.Clear();
        _validator.Clear();
    }

    private static void InitializeGraphNodesAndEdges(GridGraph graph)
    {
        for (var i = 0; i < 7; i++) graph.Nodes.Add(new GridGraphNode());
        for (var i = 1; i < 7; i++)
        {
            var angle = MathF.PI * (i - 1) / 3;
            var edge = new GridGraphEdge(
                graph[0], graph[i], 
                angle, 1
            );
            graph[0].Edges.Add(edge);
            graph[i].Edges.Add(edge);
            var ni = i % 6 + 1;
            edge = new GridGraphEdge(
                graph[i], graph[ni],
                MathF.PI * (i + 1) / 3, 1
            );
            graph[i].Edges.Add(edge);
            graph[ni].Edges.Add(edge);
            if (i > 3) continue;
            var jump = (i + 2) % 6 + 1;
            edge = new GridGraphEdge(
                graph[i], graph[jump],
                angle, 1
            );
            graph[i].Edges.Add(edge);
            graph[jump].Edges.Add(edge);
        }
    }

    private void InitializeExecutor(PathExecutor pathExecutor)
    {
        pathExecutor.OnCommandFailed += OnCommandFailed;
        pathExecutor.OnCommandSuccess += OnCommandSuccess;
        pathExecutor.AddCommand(
            new Fireball(), 
            new Path(0, 2, 3, 3, 3, 3, 2)
        );
        pathExecutor.AddCommand(
            new MagicMissile(), 
            new Path(2, 1, 2, 2, 1, 1, 4, 0, 2, 3, 0)
        );
        pathExecutor.AddCommand(
            new MagicMissile(), 
            new Path(6, 0, 3, 3, 0, 0, 2, 1, 3, 2, 1)
        );
        pathExecutor.AddCommand(
            new MagicMissile(), 
            new Path(5, 0, 3, 3, 0, 0, 1, 1, 3, 3, 1)
        );
        pathExecutor.AddCommand(
            new MagicMissile(), 
            new Path(4, 0, 2, 3, 1, 1, 0, 1, 3, 3, 0)
        );
    }
}