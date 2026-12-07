using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Search;
using SmartHospital.Core.Simulation;
using SmartHospital.Environment;
using SmartHospital.Simulation;

namespace SmartHospital.UI;

/// <summary>Haritada bir kerede çizilecek katmanlar.</summary>
internal sealed class MapScene
{
    public TrafficController? Traffic { get; init; }
    public IReadOnlyDictionary<Guid, EdgeCondition>? TrafficSnapshot { get; init; }
    public IReadOnlyList<RouteSegment>? Route { get; init; }
    public Color RouteColor { get; init; } = Color.FromRgb(0x4F, 0xD8, 0xB0);
    public Guid? StartNodeId { get; init; }
    public Guid? GoalNodeId { get; init; }
    public IEnumerable<TripView> Trips { get; init; } = [];
    public IEnumerable<Ambulance> Ambulances { get; init; } = [];
    public IEnumerable<CaseRecord> Cases { get; init; } = [];
    public Guid? SelectedCaseId { get; init; }
    public IEnumerable<RiskZone> UserZones { get; init; } = [];
    public IReadOnlyCollection<Guid> LearnedStreetIds { get; init; } = [];
    public Rect? DraftZone { get; init; }
    public bool ShowStreetNames { get; init; } = true;
    public bool ShowRegions { get; init; } = true;
}

/// <summary>
/// Metre cinsinden şehir koordinatlarını WPF piksellerine çevirip haritayı çizer.
/// Ölçek yalnızca görüntüyü etkiler; Core koordinatları ve rota maliyetleri değişmez.
/// </summary>
internal sealed class MapRenderer
{
    private static readonly Color[] AmbulanceColors = [Color.FromRgb(0x5A, 0xB4, 0xFF), Color.FromRgb(0xFF, 0x7E, 0xD8), Color.FromRgb(0xFF, 0xE0, 0x66)];
    private readonly Canvas canvas;
    private readonly CityMap map;
    private readonly double minX, minY, maxX, maxY;
    private double scale = 1, offsetX, offsetY;

    public MapRenderer(Canvas canvas, CityMap map)
    {
        this.canvas = canvas;
        this.map = map;
        MapPoint[] points = map.BaseGraph.Nodes.Values.Select(n => n.Position).ToArray();
        minX = points.Min(p => p.XMetres) - 90;
        minY = points.Min(p => p.YMetres) - 90;
        maxX = points.Max(p => p.XMetres) + 90;
        maxY = points.Max(p => p.YMetres) + 90;
    }

    public Point ToPixel(MapPoint p) => new(offsetX + (p.XMetres - minX) * scale, offsetY + (p.YMetres - minY) * scale);

    public MapPoint ToMap(Point p) => new((p.X - offsetX) / scale + minX, (p.Y - offsetY) / scale + minY);

    public double PixelsToMetres(double pixels) => pixels / scale;

    public static Color AmbulanceColor(int index) => AmbulanceColors[index % AmbulanceColors.Length];

    public void Render(MapScene scene)
    {
        double width = Math.Max(canvas.ActualWidth, 200);
        double height = Math.Max(canvas.ActualHeight, 200);
        scale = Math.Min(width / (maxX - minX), height / (maxY - minY));
        offsetX = (width - (maxX - minX) * scale) / 2;
        offsetY = (height - (maxY - minY) * scale) / 2;
        canvas.Children.Clear();

        Graph graph = map.BaseGraph;
        // Karşılaştırma görüntüsü verilmişse canlı trafik verisine geri dönülmez.
        EdgeCondition? ConditionFor(Guid id) => scene.TrafficSnapshot is { } snapshot
            ? snapshot.GetValueOrDefault(id) : scene.Traffic?.ConditionOf(id);
        if (scene.ShowRegions)
        {
            foreach (MapRegion region in map.Regions)
            {
                Point a = ToPixel(new MapPoint(Math.Max(region.MinXMetres, minX), Math.Max(region.MinYMetres, minY)));
                Point b = ToPixel(new MapPoint(Math.Min(region.MaxXMetres, maxX), Math.Min(region.MaxYMetres, maxY)));
                AddRect(a, b, Color.FromArgb(14, 255, 255, 255), Color.FromArgb(40, 160, 190, 210), 1, dashed: true);
                AddText(region.Name, a.X + 6, a.Y + 4, 10.5, Color.FromArgb(120, 170, 195, 215), bold: true);
            }
        }

        foreach (RiskZone zone in scene.UserZones.Where(z => z.Corner1 is not null && z.Corner2 is not null))
        {
            Point a = ToPixel(zone.Corner1!);
            Point b = ToPixel(zone.Corner2!);
            AddRect(a, b, Color.FromArgb(55, 255, 150, 40), Color.FromRgb(0xFF, 0x96, 0x28), 1.5, dashed: true);
            AddText("⚠ " + zone.Name, Math.Min(a.X, b.X) + 4, Math.Min(a.Y, b.Y) + 2, 11, Color.FromRgb(0xFF, 0xC0, 0x80), bold: true);
        }

        if (scene.DraftZone is { } draft)
        {
            AddRect(draft.TopLeft, draft.BottomRight, Color.FromArgb(40, 255, 150, 40), Color.FromRgb(0xFF, 0xC0, 0x80), 1.5, dashed: true);
        }

        // Öğrenilmiş risk kümesi: üye sokaklar parlak bir alt çizgiyle vurgulanır.
        foreach (Edge edge in graph.Edges.Values.Where(e => scene.LearnedStreetIds.Contains(map.StreetOfEdge(e.EdgeId).StreetId)))
        {
            AddLine(graph, edge, Color.FromArgb(150, 0xE0, 0x4D, 0xFF), 13 * Math.Max(scale, 0.25) / 0.45, dashed: false);
        }

        foreach (Edge edge in graph.Edges.Values)
        {
            EdgeCondition? condition = ConditionFor(edge.EdgeId);
            double kmh = edge.FreeFlowSpeedMetresPerSecond * 3.6;
            double thickness = kmh >= 60 ? 5.5 : kmh >= 45 ? 4.2 : 3.2;
            Color color = Color.FromRgb(0x46, 0x5E, 0x70);
            if (condition is { IsClosed: true })
            {
                color = Color.FromRgb(0xE0, 0x3C, 0x3C);
            }
            else if (condition is { SpeedFactor: <= 0.3 })
            {
                color = Color.FromRgb(0xE8, 0x55, 0x3A);
            }
            else if (condition is { SpeedFactor: < 1 })
            {
                color = Color.FromRgb(0xF2, 0xA0, 0x3A);
            }

            AddLine(graph, edge, color, thickness, dashed: condition?.IsClosed == true);
        }

        foreach (Edge edge in graph.Edges.Values.Where(e => ConditionFor(e.EdgeId)?.IsClosed == true))
        {
            Point a = ToPixel(graph.Nodes[edge.FromNodeId].Position);
            Point b = ToPixel(graph.Nodes[edge.ToNodeId].Position);
            AddText("✖", (a.X + b.X) / 2 - 5, (a.Y + b.Y) / 2 - 9, 13, Color.FromRgb(0xFF, 0x60, 0x60), bold: true);
        }

        if (scene.Route is { Count: > 0 } route)
        {
            foreach (RouteSegment segment in route)
            {
                AddSegment(graph, segment.FromNodeId, segment.ToNodeId, scene.RouteColor, 7, false, 0.95);
            }
        }

        int index = 0;
        Dictionary<Guid, int> ambulanceIndex = scene.Ambulances.ToDictionary(a => a.AmbulanceId, _ => index++);
        foreach (TripView trip in scene.Trips)
        {
            Color color = AmbulanceColor(ambulanceIndex.GetValueOrDefault(trip.AmbulanceId));
            foreach (RouteSegment segment in trip.Segments.Skip(trip.CurrentIndex))
            {
                AddSegment(graph, segment.FromNodeId, segment.ToNodeId, color, 2.5, true, 0.9);
            }
        }

        if (scene.ShowStreetNames)
        {
            DrawStreetNames(graph);
        }

        foreach (Node node in graph.Nodes.Values)
        {
            Point p = ToPixel(node.Position);
            switch (node.Kind)
            {
                case NodeKind.HospitalEntrance:
                    DrawHospital(p, node.Name.Replace(" girişi", string.Empty));
                    break;
                case NodeKind.AmbulanceStation:
                    AddBox(p, 18, Color.FromRgb(0x2F, 0x7B, 0xD8), "🚑", Colors.White);
                    AddText(node.Name, p.X + 12, p.Y - 7, 10.5, Color.FromRgb(0x9C, 0xC8, 0xFF), bold: true);
                    break;
                default:
                    AddDot(p, 2.6, Color.FromRgb(0x8D, 0xA4, 0xB5));
                    break;
            }
        }

        if (scene.StartNodeId is { } start && graph.Nodes.ContainsKey(start))
        {
            AddRing(ToPixel(graph.Nodes[start].Position), 11, Color.FromRgb(0x4F, 0xD8, 0xB0), "B");
        }

        if (scene.GoalNodeId is { } goal && graph.Nodes.ContainsKey(goal))
        {
            AddRing(ToPixel(graph.Nodes[goal].Position), 11, Color.FromRgb(0xFF, 0xD1, 0x66), "H");
        }

        foreach (CaseRecord record in scene.Cases.Where(r => r.Case.Status < CaseStatus.InTransport))
        {
            Point p = ToPixel(graph.Nodes[record.Case.IncidentNodeId].Position);
            Color color = Display.PriorityColor(record.Case.TriagePriority);
            bool selected = record.Case.CaseId == scene.SelectedCaseId;
            AddDot(p, selected ? 11 : 8, color, selected ? Colors.White : Color.FromRgb(0x20, 0x20, 0x20), selected ? 2.5 : 1.2);
            AddText("✚", p.X - 5, p.Y - 9, 11, Color.FromRgb(0x30, 0x10, 0x10), bold: true);
        }

        foreach (Ambulance ambulance in scene.Ambulances)
        {
            Point p = AmbulancePixel(graph, ambulance);
            int i = ambulanceIndex.GetValueOrDefault(ambulance.AmbulanceId);
            AddBox(p, 20, AmbulanceColor(i), $"A{i + 1}", Color.FromRgb(0x10, 0x18, 0x20));
        }
    }

    private Point AmbulancePixel(Graph graph, Ambulance ambulance)
    {
        MapPosition position = ambulance.Position;
        Point from = ToPixel(graph.Nodes[position.NodeId].Position);
        if (position.EdgeId is { } edgeId && graph.Edges.TryGetValue(edgeId, out Edge? edge))
        {
            Point to = ToPixel(graph.Nodes[edge.ToNodeId].Position);
            return new Point(from.X + (to.X - from.X) * position.Progress, from.Y + (to.Y - from.Y) * position.Progress);
        }

        return from;
    }

    private void DrawStreetNames(Graph graph)
    {
        foreach (Street street in map.Streets.Where(s => s.EdgeIds.Count >= 2))
        {
            Edge longest = street.EdgeIds.Select(id => graph.Edges[id]).OrderByDescending(e => e.LengthMetres).First();
            Point a = ToPixel(graph.Nodes[longest.FromNodeId].Position);
            Point b = ToPixel(graph.Nodes[longest.ToNodeId].Position);
            bool vertical = Math.Abs(a.X - b.X) < Math.Abs(a.Y - b.Y);
            var text = new TextBlock
            {
                Text = street.Name + (street.IsOneWay ? " ➜" : string.Empty),
                FontSize = 9.5,
                Foreground = new SolidColorBrush(Color.FromArgb(200, 0xC9, 0xD6, 0xE0))
            };
            if (vertical)
            {
                text.LayoutTransform = new RotateTransform(-90);
                Canvas.SetLeft(text, (a.X + b.X) / 2 + 4);
                Canvas.SetTop(text, Math.Min(a.Y, b.Y) + Math.Abs(a.Y - b.Y) / 2 - 30);
            }
            else
            {
                Canvas.SetLeft(text, Math.Min(a.X, b.X) + Math.Abs(a.X - b.X) / 2 - 30);
                Canvas.SetTop(text, (a.Y + b.Y) / 2 + 3);
            }

            text.IsHitTestVisible = false;
            canvas.Children.Add(text);
        }
    }

    private void DrawHospital(Point p, string name)
    {
        AddBox(p, 22, Color.FromRgb(0xF4, 0xF7, 0xF9), "✚", Color.FromRgb(0xE0, 0x3C, 0x3C));
        AddText(name, p.X + 14, p.Y - 8, 11, Color.FromRgb(0xFF, 0xB4, 0xB4), bold: true);
    }

    private void AddLine(Graph graph, Edge edge, Color color, double thickness, bool dashed) =>
        AddSegment(graph, edge.FromNodeId, edge.ToNodeId, color, thickness, dashed, 1);

    private void AddSegment(Graph graph, Guid from, Guid to, Color color, double thickness, bool dashed, double opacity)
    {
        Point a = ToPixel(graph.Nodes[from].Position);
        Point b = ToPixel(graph.Nodes[to].Position);
        var line = new Line
        {
            X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y,
            Stroke = new SolidColorBrush(color),
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Opacity = opacity,
            IsHitTestVisible = false
        };
        if (dashed)
        {
            line.StrokeDashArray = [2, 1.5];
        }

        canvas.Children.Add(line);
    }

    private void AddRect(Point a, Point b, Color fill, Color stroke, double thickness, bool dashed)
    {
        var rect = new Rectangle
        {
            Width = Math.Abs(b.X - a.X),
            Height = Math.Abs(b.Y - a.Y),
            Fill = new SolidColorBrush(fill),
            Stroke = new SolidColorBrush(stroke),
            StrokeThickness = thickness,
            RadiusX = 4,
            RadiusY = 4,
            IsHitTestVisible = false
        };
        if (dashed)
        {
            rect.StrokeDashArray = [4, 3];
        }

        Canvas.SetLeft(rect, Math.Min(a.X, b.X));
        Canvas.SetTop(rect, Math.Min(a.Y, b.Y));
        canvas.Children.Add(rect);
    }

    private void AddDot(Point p, double radius, Color fill, Color? stroke = null, double strokeThickness = 0)
    {
        var dot = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = new SolidColorBrush(fill),
            Stroke = stroke is null ? null : new SolidColorBrush(stroke.Value),
            StrokeThickness = strokeThickness,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(dot, p.X - radius);
        Canvas.SetTop(dot, p.Y - radius);
        canvas.Children.Add(dot);
    }

    private void AddRing(Point p, double radius, Color color, string label)
    {
        var ring = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Stroke = new SolidColorBrush(color),
            StrokeThickness = 3,
            Fill = new SolidColorBrush(Color.FromArgb(70, color.R, color.G, color.B)),
            IsHitTestVisible = false
        };
        Canvas.SetLeft(ring, p.X - radius);
        Canvas.SetTop(ring, p.Y - radius);
        canvas.Children.Add(ring);
        AddText(label, p.X - 4, p.Y - 26, 12, color, bold: true);
    }

    private void AddBox(Point p, double size, Color fill, string label, Color labelColor)
    {
        var border = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(fill),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x10, 0x18, 0x20)),
            BorderThickness = new Thickness(1.2),
            IsHitTestVisible = false,
            Child = new TextBlock
            {
                Text = label,
                FontSize = size * 0.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(labelColor),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        Canvas.SetLeft(border, p.X - size / 2);
        Canvas.SetTop(border, p.Y - size / 2);
        canvas.Children.Add(border);
    }

    private void AddText(string text, double x, double y, double size, Color color, bool bold = false)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = new SolidColorBrush(color),
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(block, x);
        Canvas.SetTop(block, y);
        canvas.Children.Add(block);
    }
}
