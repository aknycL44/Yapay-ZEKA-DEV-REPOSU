using System.Text.Json;
using SmartHospital.Core;
using SmartHospital.Core.Navigation;

namespace SmartHospital.Environment;

/// <summary>
/// data/city-map.json dosyasını okuyup CityMap üretir. Sokaklar düğüm dizileriyle tanımlanır;
/// ardışık iki düğüm arasında (tek yönlü değilse iki yönde) kenar oluşturulur.
/// Kenar uzunluğu iki düğüm arasındaki kuş uçuşu uzaklıktır; harita eksenlere paralel olduğu için
/// Manhattan ve Euclidean sezgiselleri güvenli alt sınır kalır.
/// </summary>
public static class CityMapLoader
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static CityMap LoadFromFile(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Harita dosyası bulunamadı: {path}", path);
        }

        return LoadFromJson(File.ReadAllText(path));
    }

    public static CityMap LoadFromJson(string json)
    {
        MapDocument document = JsonSerializer.Deserialize<MapDocument>(json, Options)
            ?? throw new InvalidDataException("Harita JSON içeriği boş.");

        if (document.Nodes.Count == 0 || document.Streets.Count == 0)
        {
            throw new InvalidDataException("Harita en az bir düğüm ve bir sokak içermelidir.");
        }

        var nodeKeys = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var nodes = new List<Node>();
        foreach (NodeDocument item in document.Nodes)
        {
            if (string.IsNullOrWhiteSpace(item.Key))
            {
                throw new InvalidDataException("Düğüm anahtarı boş olamaz.");
            }

            if (!Enum.TryParse(item.Kind, ignoreCase: true, out NodeKind kind) || !Enum.IsDefined(kind))
            {
                throw new InvalidDataException($"{item.Key}: tanımsız düğüm türü '{item.Kind}'.");
            }

            Guid id = StableIds.Node(item.Key);
            if (!nodeKeys.TryAdd(item.Key, id))
            {
                throw new InvalidDataException($"Yinelenen düğüm anahtarı: {item.Key}");
            }

            nodes.Add(new Node(id, string.IsNullOrWhiteSpace(item.Name) ? item.Key : item.Name, kind, new MapPoint(item.X, item.Y)));
        }

        Dictionary<Guid, MapPoint> positions = nodes.ToDictionary(node => node.NodeId, node => node.Position);
        var edges = new List<Edge>();
        var streets = new List<Street>();
        var streetKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (StreetDocument item in document.Streets)
        {
            if (string.IsNullOrWhiteSpace(item.Key) || !streetKeys.Add(item.Key))
            {
                throw new InvalidDataException($"Sokak anahtarı boş veya tekrarlı: '{item.Key}'.");
            }

            if (!double.IsFinite(item.SpeedKmh) || item.SpeedKmh <= 0)
            {
                throw new InvalidDataException($"{item.Name}: hız pozitif olmalıdır.");
            }

            double speed = item.SpeedKmh / 3.6;
            var streetEdges = new List<Guid>();
            foreach (List<string> segment in item.Segments)
            {
                if (segment.Count < 2)
                {
                    throw new InvalidDataException($"{item.Name}: her parça en az iki düğüm içermelidir.");
                }

                for (int i = 0; i + 1 < segment.Count; i++)
                {
                    Guid from = nodeKeys.TryGetValue(segment[i], out Guid a) ? a : throw new InvalidDataException($"{item.Name}: bilinmeyen düğüm {segment[i]}");
                    Guid to = nodeKeys.TryGetValue(segment[i + 1], out Guid b) ? b : throw new InvalidDataException($"{item.Name}: bilinmeyen düğüm {segment[i + 1]}");
                    double length = Distance(positions[from], positions[to]);

                    Guid forward = StableIds.From("edge", $"{item.Key}:{segment[i]}>{segment[i + 1]}");
                    edges.Add(new Edge(forward, from, to, length, speed));
                    streetEdges.Add(forward);
                    if (!item.OneWay)
                    {
                        Guid backward = StableIds.From("edge", $"{item.Key}:{segment[i + 1]}>{segment[i]}");
                        edges.Add(new Edge(backward, to, from, length, speed));
                        streetEdges.Add(backward);
                    }
                }
            }

            streets.Add(new Street(StableIds.Street(item.Key), item.Name, speed, item.OneWay, streetEdges));
        }

        var regionKeys = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var regions = new List<MapRegion>();
        foreach (RegionDocument item in document.Regions)
        {
            Guid id = StableIds.Region(item.Key);
            if (!regionKeys.TryAdd(item.Key, id))
            {
                throw new InvalidDataException($"Yinelenen bölge anahtarı: {item.Key}");
            }

            regions.Add(new MapRegion(id, item.Name, item.MinX, item.MinY, item.MaxX, item.MaxY));
        }

        var graph = new Graph(StableIds.From("graph", document.GraphKey ?? "city"), nodes, edges);
        return new CityMap(document.MapName ?? "Şehir haritası", graph, streets, regions, nodeKeys, regionKeys);
    }

    private static double Distance(MapPoint a, MapPoint b) =>
        Math.Sqrt(Math.Pow(a.XMetres - b.XMetres, 2) + Math.Pow(a.YMetres - b.YMetres, 2));

    private sealed class MapDocument
    {
        public string? MapName { get; set; }
        public string? GraphKey { get; set; }
        public List<NodeDocument> Nodes { get; set; } = [];
        public List<StreetDocument> Streets { get; set; } = [];
        public List<RegionDocument> Regions { get; set; } = [];
    }

    private sealed class NodeDocument
    {
        public string Key { get; set; } = string.Empty;
        public string? Name { get; set; }
        public string Kind { get; set; } = nameof(NodeKind.Intersection);
        public double X { get; set; }
        public double Y { get; set; }
    }

    private sealed class StreetDocument
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public double SpeedKmh { get; set; }
        public bool OneWay { get; set; }
        public List<List<string>> Segments { get; set; } = [];
    }

    private sealed class RegionDocument
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public double MinX { get; set; }
        public double MinY { get; set; }
        public double MaxX { get; set; }
        public double MaxY { get; set; }
    }
}
