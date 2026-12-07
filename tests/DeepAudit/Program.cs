using SmartHospital.Core;
using SmartHospital.Core.Contracts;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Search;
using SmartHospital.Core.Simulation;
using SmartHospital.Environment;
using SmartHospital.ExpertSystem;
using SmartHospital.Fuzzy;
using SmartHospital.GameTheory.AlphaBeta;
using SmartHospital.GameTheory.Common;
using SmartHospital.GameTheory.Minimax;
using SmartHospital.Persistence;
using SmartHospital.Search.Informed;
using SmartHospital.Search.Uninformed;
using SmartHospital.Simulation;
using System.Globalization;
using System.Text.Json;
using System.Collections.Concurrent;

// Independent diagnostic harness; never part of student submission.
var counts = new Dictionary<string,(int ok,int bad)>();
var reported = new Dictionary<string,int>();
void Check(string group, bool ok, string detail = "")
{
    var c = counts.GetValueOrDefault(group);
    counts[group] = (c.ok+(ok?1:0), c.bad+(ok?0:1));
    if(!ok && reported.GetValueOrDefault(group)<10)
    {
        Console.WriteLine($"FAIL | {group} | {detail}");
        reported[group]=reported.GetValueOrDefault(group)+1;
    }
}
void Probe(string group, Func<bool> f, string detail)
{
    try { Check(group,f(),detail); } catch(Exception ex) { Check(group,false,detail+" "+ex.GetType().Name+": "+ex.Message); }
}
bool Reject(Action a)
{
    try { a(); return false; } catch(ArgumentException) { return true; } catch(InvalidOperationException) { return true; }
}
bool Near(double a,double b) => Math.Abs(a-b)<=1e-7*Math.Max(1,Math.Abs(b));
var rand=new Random(20261207);
string Data(string file)=>Path.Combine("data",file);
var map=CityMapLoader.LoadFromFile(Data("city-map.json"));
var setup=StaticDataLoader.LoadSetup(Data("simulation-setup.json"));
var profiles=StaticDataLoader.LoadProfiles(Data("patient-profiles.json"));
var catalog=new MedicalKnowledgeLoader().LoadFromFile(Data("medical-knowledge.json"));
var advisor=new ForwardChainingAdvisor(catalog);
var engineF=FuzzyTriageEngine.LoadFromFile(Data("fuzzy-triage.json"));
var triage=new FuzzyTriageEvaluator(engineF);
var now=new DateTimeOffset(2026,12,7,9,0,0,TimeSpan.Zero);
ISearchAlgorithm[] algorithms=[new BreadthFirstSearch(),new DepthFirstSearch(),new UniformCostSearch(),new GreedyBestFirstSearch(),new AStarSearch()];
double Weight(Edge e,CostMetric m)=>m==CostMetric.Distance?e.LengthMetres:e.FreeFlowDurationSeconds;
// Bellman-Ford independent reference for weighted paths, and unit-weight reference for BFS.
double Reference(Graph g,Guid a,Guid b,CostMetric m,bool hops)
{
    var d=g.Nodes.Keys.ToDictionary(k=>k,k=>double.PositiveInfinity); d[a]=0;
    for(int i=1;i<g.Nodes.Count;i++){
        bool change=false;
        foreach(var e in g.Edges.Values){
            double v=d[e.FromNodeId]+(hops?1:Weight(e,m));
            if(v<d[e.ToNodeId]){d[e.ToNodeId]=v;change=true;}
        }
        if(!change)break;
    }
    return d[b];
}
void SearchTrial(Graph g,Guid a,Guid b,CostMetric m,HeuristicKind kind,double speed,string group)
{
    double optimum=Reference(g,a,b,m,false), hops=Reference(g,a,b,m,true);
    foreach(var alg in algorithms){
        Probe(group,()=>{
            bool informed=alg.Algorithm is SearchAlgorithm.AStar or SearchAlgorithm.GreedyBestFirst;
            var r=alg.Search(new SearchRequest(g,a,b,alg.Algorithm,m,null,false,informed?new HeuristicOptions(kind,speed):null));
            if(a==b)return r.Status==SearchStatus.AlreadyAtGoal && r.RouteSegments.Count==0 && r.TotalCost==0;
            if(double.IsPositiveInfinity(optimum))return r.Status==SearchStatus.TargetUnreachable && r.RouteSegments.Count==0;
            if(r.Status!=SearchStatus.PathFound || r.TotalCost is not double cost || r.RouteSegments.Count==0)return false;
            Guid node=a;double sum=0,dist=0,duration=0;
            foreach(var seg in r.RouteSegments){
                if(!g.Edges.TryGetValue(seg.EdgeId,out var e)||e.FromNodeId!=node||seg.FromNodeId!=node||seg.ToNodeId!=e.ToNodeId)return false;
                node=e.ToNodeId;sum+=Weight(e,m);dist+=e.LengthMetres;duration+=e.FreeFlowDurationSeconds;
            }
            if(node!=b||!Near(sum,cost)||!Near(dist,r.TotalDistanceMetres??-1)||!Near(duration,r.EstimatedTravelSeconds??-1)||cost<optimum-1e-7*Math.Max(1,optimum))return false;
            if(alg.Algorithm is SearchAlgorithm.Ucs or SearchAlgorithm.AStar) return Near(cost,optimum);
            if(alg.Algorithm==SearchAlgorithm.Bfs)return r.RouteSegments.Count==hops;
            return true;
        },$"{alg.Algorithm} {m} {kind} {a} -> {b}");
    }
}
var nodes=map.BaseGraph.Nodes.Keys.ToArray();
for(int i=0;i<450;i++){
    var traffic=new TrafficController(map);
    if(i%3!=0)traffic.RandomizeCongestion(rand,rand.Next(1,12));
    if(i%4==0)foreach(var street in map.Streets.OrderBy(_=>rand.Next()).Take(5))traffic.SetStreetCondition(street.StreetId,1,true);
    var a=nodes[rand.Next(nodes.Length)];var b=nodes[rand.Next(nodes.Length)];
    foreach(var m in Enum.GetValues<CostMetric>())SearchTrial(traffic.CurrentGraph,a,b,m,i%2==0?HeuristicKind.Manhattan:HeuristicKind.Euclidean,map.MaximumSpeedMetresPerSecond,"CITY_SEARCH");
}
for(int i=0;i<250;i++){
    int n=rand.Next(4,26);
    var ns=Enumerable.Range(0,n).Select(j=>new Node(Guid.NewGuid(),"N"+j,NodeKind.Intersection,new MapPoint(rand.Next(0,200),rand.Next(0,200)))).ToArray();
    var es=new List<Edge>();
    for(int a=0;a<n;a++)for(int b=0;b<n;b++)if(a!=b&&rand.NextDouble()<0.16){
        double len=Math.Max(1,Math.Abs(ns[a].Position.XMetres-ns[b].Position.XMetres)+Math.Abs(ns[a].Position.YMetres-ns[b].Position.YMetres))+rand.Next(0,40);
        es.Add(new Edge(Guid.NewGuid(),ns[a].NodeId,ns[b].NodeId,len,rand.Next(1,31)));
        if(rand.NextDouble()<0.15)es.Add(new Edge(Guid.NewGuid(),ns[a].NodeId,ns[b].NodeId,len+rand.Next(1,20),rand.Next(1,31)));
    }
    var g=new Graph(Guid.NewGuid(),ns,es);
    foreach(var m in Enum.GetValues<CostMetric>())SearchTrial(g,ns[rand.Next(n)].NodeId,ns[rand.Next(n)].NodeId,m,i%2==0?HeuristicKind.Manhattan:HeuristicKind.Euclidean,30,"RANDOM_SEARCH");
}
Probe("REGRESSION",()=>{
    var a=new Node(Guid.NewGuid(),"A",NodeKind.Intersection,new MapPoint(0,0));
    var b=new Node(Guid.NewGuid(),"B",NodeKind.Intersection,new MapPoint(3e200,4e200));
    return new Graph(Guid.NewGuid(),[a,b],[new Edge(Guid.NewGuid(),a.NodeId,b.NodeId,5.1e200,1)]).Edges.Count==1;
},"large finite coordinate");
for(int i=0;i<300;i++){
    var req=Enumerable.Range(0,rand.Next(2,9)).Select(j=>new ResourceRequest(Guid.NewGuid(),j%2==0?RequestSide.Emergency:RequestSide.Planned,null,"R"+j,new ResourceRequirement(rand.Next(1,3),rand.Next(0,3)),rand.Next(0,30),rand.Next(0,15))).ToArray();
    int rooms=rand.Next(0,6),beds=rand.Next(0,6),depth=rand.Next(1,7);
    var first=i%2==0?GamePlayer.Max:GamePlayer.Min;
    var sc=new GameScenario(Guid.NewGuid(),new ResourceRequirement(rooms,beds),req,depth,first);
    // Independent recursion on bit-mask and remaining capacity; no GameTree or ResourceGameRules.
    double Oracle(int mask,int r,int b,bool max,int d){
        int[] legal=Enumerable.Range(0,req.Length).Where(j=>(mask&(1<<j))==0 && (req[j].Side==RequestSide.Emergency)==max && req[j].Need.OperatingRooms<=r && req[j].Need.IcuBeds<=b).ToArray();
        bool other=Enumerable.Range(0,req.Length).Any(j=>(mask&(1<<j))==0 && (req[j].Side==RequestSide.Emergency)!=max && req[j].Need.OperatingRooms<=r && req[j].Need.IcuBeds<=b);
        if(d==0 || (legal.Length==0&&!other))return req.Select((q,j)=>((mask&(1<<j))!=0?q.Benefit:-q.DelayPenalty)*(q.Side==RequestSide.Emergency?1:-1)).Sum();
        if(legal.Length==0)return Oracle(mask,r,b,!max,d-1);
        var values=legal.Select(j=>Oracle(mask|(1<<j),r-req[j].Need.OperatingRooms,b-req[j].Need.IcuBeds,!max,d-1));
        return max?values.Max():values.Min();
    }
    Probe("GAME_ORACLE",()=>{
        var tree=GameTree.Build(sc);var m=new MinimaxSearch().Search(tree);var ab=new AlphaBetaSearch().Search(tree);
        double oracle=Oracle(0,rooms,beds,first==GamePlayer.Max,depth);
        return m.RootUtility==oracle && ab.RootUtility==oracle && m.BestMove?.RequestId==ab.BestMove?.RequestId && m.BestMove?.IsPass==ab.BestMove?.IsPass && ab.VisitedNodeCount+ab.PrunedNodeCount==tree.TotalNodeCount && m.VisitedNodeCount==tree.TotalNodeCount;
    },$"seed-index {i}");
}
var gameReq=new ResourceRequest(Guid.NewGuid(),RequestSide.Emergency,null,"A",new ResourceRequirement(1,0),2,1);
var game=new GameScenario(Guid.NewGuid(),new ResourceRequirement(1,0),[gameReq],3);
Probe("REGRESSION",()=>Reject(()=>ResourceGameRules.Apply(game,ResourceGameState.Initial(game),ResourceGameMove.Pass(GamePlayer.Max))),"illegal pass");
var terminal=new GameScenario(Guid.NewGuid(),new ResourceRequirement(0,0),[gameReq],3);
Probe("REGRESSION",()=>Reject(()=>ResourceGameRules.Apply(terminal,ResourceGameState.Initial(terminal),ResourceGameMove.Pass(GamePlayer.Max))),"terminal pass");
var matcher=new ConditionMatcher();
var condition=new MedicalFact("BodyTemperature","Comparison","38",">=");
Probe("REGRESSION",()=>!matcher.TryMatchCondition(condition,[new Fact(new MedicalFact("BodyTemperature","Measurement","38,5"),FactSource.Input)],out _),"comma decimal");
var sites=map.Streets.SelectMany(s=>map.NodesOf(s).Where(id=>map.BaseGraph.Nodes[id].Kind==NodeKind.Intersection).Select(id=>new IncidentSite(id,s.StreetId,map.RegionOf(map.BaseGraph.Nodes[id].Position)?.RegionId))).ToArray();
var gen=new PatientGenerator(profiles,sites,key=>map.RegionByKey(key));
for(int i=0;i<2000;i++){
    Probe("PATIENT_INFERENCE",()=>{
        var g=gen.Generate(rand,now);var c=g.Case;var fs=ObservationFactBuilder.Build(c,null);
        var result=advisor.Infer(c.CaseId.ToString(),fs);
        return g.Patient.AgeOn(DateOnly.FromDateTime(now.UtcDateTime))==c.AgeAtCase && fs.All(f=>f.Proposition.Value!="Unknown"&&f.Source==FactSource.Input&&f.Proposition.Subject!="Disease") && result.CaseId==c.CaseId.ToString() && result.Steps.Select(s=>s.SelectedRuleId).Distinct().Count()==result.Steps.Count;
    },$"generated {i}");
    Probe("FUZZY_RANDOM",()=>{
        int? sys=i%7==0?null:rand.Next(60,241);int? dia=i%11==0?null:rand.Next(35,sys.HasValue?sys.Value:160);
        if(sys.HasValue&&dia>=sys)dia=sys-1;
        decimal? temp=i%5==0?null:rand.Next(320,431)/10m;int? pain=i%3==0?null:rand.Next(11);
        var r=engineF.Evaluate(new TriageInput(new VitalSigns(sys,dia,temp,pain,[]),rand.Next(121)));
        if(r.CentroidDenominator==0)return r.UrgencyScore==null && r.Priority==TriagePriority.Indeterminate;
        double denom=r.AggregatedOutput.Sum(p=>p.Membership),numer=r.AggregatedOutput.Sum(p=>p.X*p.Membership);
        return r.UrgencyScore is >=0 and <=100 && Near(numer/denom,r.UrgencyScore.Value)&&Near(denom,r.CentroidDenominator)&&Near(numer,r.CentroidNumerator)&&r.AggregatedOutput.All(p=>p.Membership is >=0 and <=1);
    },$"random {i}");
}
var fuzzyJson=JsonSerializer.Deserialize<FuzzyTriageConfig>(File.ReadAllText(Data("fuzzy-triage.json")),new JsonSerializerOptions{PropertyNameCaseInsensitive=true})!;
fuzzyJson.Output.Max=200;
Probe("REGRESSION",()=>Reject(()=>new FuzzyTriageEngine(fuzzyJson)),"invalid fuzzy output scale");
var fixture=gen.Generate(rand,now);
PatientCase LabCase(string code,decimal val,string unit)=>new(Guid.NewGuid(),fixture.Patient.PatientId,CaseOrigin.Manual,now,fixture.Case.AgeAtCase,fixture.Case.Observations,[new LabResult(code,val,unit)],fixture.Case.IncidentNodeId);
Probe("REGRESSION",()=>ObservationFactBuilder.Build(LabCase("GlucoseMgDl",195,"mg/dL"),null).Any(f=>f.Proposition.Subject=="Lab.GlucoseMgDl"&&f.Proposition.Value=="195"),"unprefixed lab code");
Probe("REGRESSION",()=>ObservationFactBuilder.Build(LabCase("Lab.GlucoseMgDl",195,"mg/dL"),null).Any(f=>f.Proposition.Subject=="Lab.GlucoseMgDl"&&f.Proposition.Value=="195"),"legacy prefixed lab code");
Probe("REGRESSION",()=>Reject(()=>ObservationFactBuilder.Build(LabCase("Lab.GlucoseMgDl",10,"mmol/L"),null)),"wrong glucose unit");
Probe("REGRESSION",()=>Reject(()=>ObservationFactBuilder.Build(LabCase("GlucoseMgDl",-10,"mg/dL"),null)),"negative lab measurement");
string dbPath=Path.Combine(Path.GetTempPath(),"stress-"+Guid.NewGuid()+".db");
try{
    var db=new HospitalDatabase(dbPath); db.SavePatient(fixture.Patient);
    var c=LabCase("Lab.GlucoseMgDl",195,"mg/dL");
    for(int k=1;k<=(int)CaseStatus.MedicallyEvaluated;k++)c.TransitionTo((CaseStatus)k);
    c.RecordVerifiedDiagnosis("D001","stress",now);db.SaveCase(c);
    Probe("REGRESSION",()=>!db.GetVerifiedCases().Any(x=>x.CaseId==c.CaseId),"verified open case excluded");
    for(int k=(int)CaseStatus.InterventionInProgress;k<=(int)CaseStatus.Discharged;k++)c.TransitionTo((CaseStatus)k);
    db.SaveCase(c);
    Probe("REGRESSION",()=>!db.GetVerifiedCases().Any(x=>x.CaseId==c.CaseId),"discharged without close excluded");
    c.Close(now);db.SaveCase(c);
    Probe("REGRESSION",()=>db.GetVerifiedCases().Any(x=>x.CaseId==c.CaseId),"closed verified included");
    for(int i=0;i<150;i++){
        var g=gen.Generate(rand,now); db.SavePatient(g.Patient);db.SaveCase(g.Case);
        Probe("SQLITE_ROUNDTRIP",()=>{var loaded=new HospitalDatabase(dbPath).GetCases(g.Patient.PatientId).Single();return loaded.CaseId==g.Case.CaseId&&loaded.AgeAtCase==g.Case.AgeAtCase&&loaded.Observations.BodyTemperature==g.Case.Observations.BodyTemperature&&loaded.LabResults.Count==g.Case.LabResults.Count;},"record "+i);
    }
}finally{if(File.Exists(dbPath))File.Delete(dbPath);}
var small=new Hospital(Guid.NewGuid(),"Audit",setup.Hospitals[0].EntranceNodeId,["Acil Tıp"],[],new HospitalResource(10,2,1));
var ledger=new ResourceLedger([small]);var request=Guid.NewGuid();var owner=Guid.NewGuid();
ledger.TryReserve(request,small.HospitalId,owner,new HospitalResource(1,0,0),now,out _,out _);
Probe("NEW_EDGE_CASE",()=>!ledger.TryReserve(request,small.HospitalId,Guid.NewGuid(),new HospitalResource(1,0,0),now,out _,out _),"same request different case");
Probe("NEW_EDGE_CASE",()=>!ledger.TryReserve(request,small.HospitalId,owner,new HospitalResource(2,0,0),now,out _,out _),"same request different amount");
for(int i=0;i<30;i++){
    var l=new ResourceLedger([small]);int success=0;
    Parallel.For(0,100,j=>{if(l.TryReserve(Guid.NewGuid(),small.HospitalId,Guid.NewGuid(),new HospitalResource(1,0,0),now,out _,out _))Interlocked.Increment(ref success);});
    Check("PARALLEL_CAPACITY",success==10 && l.Available(small.HospitalId).GeneralBeds==0,"concurrent batch "+i);
}
SimulationEngine NewEngine(int count,TrafficController traffic)=>new(new ResourceLedger(setup.Hospitals),setup.Ambulances.Take(count).Select(a=>new Ambulance(a.AmbulanceId,a.Name,a.StationNodeId)),()=>traffic.CurrentGraph,new AStarSearch(),new HeuristicOptions(HeuristicKind.Manhattan,map.MaximumSpeedMetresPerSecond),advisor,triage,_=>null,now){ActiveAmbulanceCount=count};
var timeEngine=NewEngine(1,new TrafficController(map));
Probe("NEW_EDGE_CASE",()=>{timeEngine.RunFor(6,5);return Near(timeEngine.SimulationSeconds,6);},"RunFor(6,5) overshoots");
var zeroEngine=NewEngine(1,new TrafficController(map));
// Time-box the invalid-step probe; its worker is background and process exits after test.
var zero=Task.Run(()=>Reject(()=>zeroEngine.RunFor(1,0)));
Check("NEW_EDGE_CASE",zero.Wait(100)&&zero.Result,"RunFor zero step fails to terminate or reject");
var invalidTraffic=new TrafficController(map);
Probe("NEW_EDGE_CASE",()=>{
    var street=map.Streets[0];var before=invalidTraffic.CurrentGraph;
    bool rejected=Reject(()=>invalidTraffic.SetStreetCondition(street.StreetId,double.Epsilon,false));
    return !rejected || (ReferenceEquals(before,invalidTraffic.CurrentGraph)&&invalidTraffic.Conditions.Count==0);
},"failed traffic rebuild leaves partial conditions");
for(int i=0;i<15;i++){
    var traffic=new TrafficController(map);var eng=NewEngine(i%3+1,traffic);var history=new List<MedicalHistoryEntry>();eng.HistoryRecorded+=history.Add;
    for(int j=0;j<20;j++)eng.AddGenerated(gen.Generate(rand,eng.NowUtc));
    bool consistent=true;
    try{
        for(int tick=0;tick<12000&&eng.HasActiveWork;tick++){
            if(tick<3000&&tick%200==0)traffic.RandomizeCongestion(rand,5);
            if(tick<3000&&tick%350==0)traffic.SetStreetCondition(map.Streets[rand.Next(map.Streets.Count)].StreetId,1,true);
            if(tick%350==100)traffic.ClearAll();
            eng.Tick(10);
            var assigned=eng.Fleet.Where(a=>a.AssignedCaseId!=null).Select(a=>a.AssignedCaseId).ToArray();
            consistent &= assigned.Distinct().Count()==assigned.Length;
        }
        int closed=eng.Records.Count(r=>r.Case.Status==CaseStatus.Discharged && r.Case.ClosedAtUtc.HasValue);
        Check("SIM_CASES",closed==20,$"batch {i} closed {closed}/20; "+string.Join(" | ",eng.Records.Where(r=>r.Case.IsActive).Take(3).Select(r=>r.Case.Status+":"+r.ProblemNote)));
        Check("SIM_INVARIANTS",consistent&&eng.Ledger.Allocations.All(a=>!a.IsActive)&&history.Count==20&&history.Select(h=>h.SourceCaseId).Distinct().Count()==20,$"batch {i}; history={history.Count}; live={eng.Ledger.Allocations.Count(a=>a.IsActive)}");
        Console.WriteLine($"SIM_BATCH {i}: {closed}/20 closed, simulated seconds {eng.SimulationSeconds}");
    }catch(Exception e){Check("SIM_CASES",false,$"batch {i}: {e}");}
}
foreach(var c in counts)Console.WriteLine($"AUDIT_SUMMARY {c.Key} PASS={c.Value.ok} FAIL={c.Value.bad}");
Console.WriteLine($"AUDIT_TOTAL PASS={counts.Values.Sum(x=>x.ok)} FAIL={counts.Values.Sum(x=>x.bad)}");
return counts.Values.Any(c=>c.bad>0)?1:0;
