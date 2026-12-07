using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using SmartHospital.UI;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Hospitals;
using SmartHospital.Core.GameTheory;
using SmartHospital.Core.Learning;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Simulation;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;
using SmartHospital.Core.Search;
using SmartHospital.Environment;
using SmartHospital.ExpertSystem;
using SmartHospital.Fuzzy;
using SmartHospital.Persistence;
using SmartHospital.Simulation;
using SmartHospital.Search.Informed;
using SmartHospital.Learning;

internal static class Program
{
    private static Dictionary<string,(int ok,int bad)> counts=new();
    static void Check(string group,bool ok,string detail)
    {
        var c=counts.GetValueOrDefault(group);
        counts[group]=(c.ok+(ok?1:0),c.bad+(ok?0:1));
        if(!ok)Console.WriteLine($"FAIL | {group} | {detail}");
    }
    static void Probe(string group,Func<bool> test,string detail)
    {
        try{Check(group,test(),detail);}catch(Exception ex){Check(group,false,detail+" "+ex);}
    }
    static bool Reject(Action a){try{a();return false;}catch(ArgumentException){return true;}catch(InvalidOperationException){return true;}}
    static T Find<T>(FrameworkElement root,string name) where T:class => root.FindName(name) as T ?? throw new InvalidOperationException(name);
    static void Invoke(FrameworkElement root,string method)
    {
        var m=root.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance)??throw new MissingMethodException(method);
        m.Invoke(root,new object[]{root,new RoutedEventArgs()});
    }
    static void Flush(Window w){w.UpdateLayout();w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);}
    [STAThread]
    static int Main(string[] args)
    {
        if(args.Contains("ui"))Ui();
        else DataAudit();
        foreach(var c in counts)Console.WriteLine($"EXTRA_SUMMARY {c.Key} PASS={c.Value.ok} FAIL={c.Value.bad}");
        return counts.Values.Any(c=>c.bad>0)?1:0;
    }
    static void DataAudit()
    {
        var map=CityMapLoader.LoadFromFile("data/city-map.json");
        var setup=StaticDataLoader.LoadSetup("data/simulation-setup.json");
        var profiles=StaticDataLoader.LoadProfiles("data/patient-profiles.json");
        var catalog=new MedicalKnowledgeLoader().LoadFromFile("data/medical-knowledge.json");
        var advisor=new ForwardChainingAdvisor(catalog);
        var triage=new FuzzyTriageEvaluator(FuzzyTriageEngine.LoadFromFile("data/fuzzy-triage.json"));
        var sites=map.Streets.SelectMany(s=>map.NodesOf(s).Where(id=>map.BaseGraph.Nodes[id].Kind==NodeKind.Intersection).Select(id=>new IncidentSite(id,s.StreetId,map.RegionOf(map.BaseGraph.Nodes[id].Position)?.RegionId))).ToArray();
        var gen=new PatientGenerator(profiles,sites,k=>map.RegionByKey(k));
        var now=new DateTimeOffset(2026,12,7,9,0,0,TimeSpan.Zero);
        var random=new Random(731);
        var streets=map.Streets.Select(s=>s.StreetId).ToArray();
        var network=new StreetNetworkInfo(map.Streets.ToDictionary(s=>s.StreetId,s=>s.Name),map.Streets.ToDictionary(s=>s.StreetId,s=>map.NeighbourStreetIds(s.StreetId)),map.Regions.ToDictionary(r=>r.RegionId,r=>r.Name));
        var regions=network.RegionNames.Keys.ToArray();
        // Independent risk cluster reference: union-find, not learner's BFS implementation.
        for(int i=0;i<250;i++)
        {
            Probe("LEARNING_ORACLE",()=>{
                var raw=Enumerable.Range(0,random.Next(1,240)).Select(j=>new VerifiedCaseSummary(Guid.NewGuid(),"D00"+random.Next(1,4),streets[random.Next(streets.Length)],regions[random.Next(regions.Length)],now.AddDays(-random.Next(0,50)),"test")).ToList();
                raw.AddRange(raw.Take(Math.Min(20,raw.Count)).ToArray());
                var valid=raw.Where(r=>r.VerifiedAtUtc>=now.AddDays(-30)&&r.VerifiedAtUtc<=now).DistinctBy(r=>r.CaseId).ToArray();
                int threshold=random.Next(1,5),minStreets=random.Next(1,4);
                var result=new RiskLearner().Learn(raw,network,now.AddDays(-30),now,new RiskClusterOptions(threshold,minStreets),now);
                var streetCounts=valid.GroupBy(r=>(r.StreetId,r.DiseaseId)).ToDictionary(g=>g.Key,g=>g.Count());
                var regionCounts=valid.GroupBy(r=>(r.RegionId,r.DiseaseId)).ToDictionary(g=>g.Key,g=>g.Count());
                if(result.VerifiedCaseCount!=valid.Length||result.IgnoredRecordCount!=raw.Count-valid.Length||result.StreetStatistics.Count!=streetCounts.Count||result.RegionStatistics.Count!=regionCounts.Count)return false;
                if(result.StreetStatistics.Any(s=>streetCounts.GetValueOrDefault((s.AreaId,s.DiseaseId))!=s.CaseCount))return false;
                if(result.RegionStatistics.Any(s=>regionCounts.GetValueOrDefault((s.AreaId,s.DiseaseId))!=s.CaseCount))return false;
                var expected=new HashSet<string>();
                foreach(var disease in streetCounts.Keys.Select(k=>k.DiseaseId).Distinct()){
                    var active=streetCounts.Where(k=>k.Key.DiseaseId==disease&&k.Value>=threshold).Select(k=>k.Key.StreetId).ToArray();
                    var parent=active.ToDictionary(x=>x,x=>x);
                    Guid Root(Guid x){while(parent[x]!=x)x=parent[x];return x;}
                    foreach(var a in active)foreach(var b in network.NeighbourStreets.GetValueOrDefault(a)??[])if(parent.ContainsKey(b))parent[Root(a)]=Root(b);
                    foreach(var g in active.GroupBy(Root).Where(g=>g.Count()>=minStreets)){
                        var ids=g.ToHashSet();
                        var evidence=valid.Where(r=>r.DiseaseId==disease&&ids.Contains(r.StreetId)).Select(r=>r.CaseId).Order();
                        expected.Add(disease+"|"+string.Join(",",ids.Order())+"|"+string.Join(",",evidence));
                    }
                }
                var actual=result.Clusters.Select(c=>c.DiseaseId+"|"+string.Join(",",c.StreetIds.Order())+"|"+string.Join(",",c.EvidenceCaseIds.Order())).ToHashSet();
                return expected.SetEquals(actual);
            },"seed index "+i);
        }
        var file=Path.Combine(Path.GetTempPath(),"audit-extra-"+Guid.NewGuid()+".db");
        try{
            var db=new HospitalDatabase(file);
            var a=gen.Generate(random,now);var b=gen.Generate(random,now);
            db.SavePatient(a.Patient);db.SavePatient(b.Patient);db.SaveCase(a.Case);
            var collision=new PatientCase(a.Case.CaseId,b.Patient.PatientId,CaseOrigin.Manual,now,b.Case.AgeAtCase,b.Case.Observations,[],b.Case.IncidentNodeId);
            collision.TransitionTo(CaseStatus.AmbulanceAssigned);
            Probe("DATA_INTEGRITY",()=>Reject(()=>db.SaveCase(collision)),"same CaseId different PatientId must reject");
            Check("DATA_INTEGRITY",db.GetCases(a.Patient.PatientId).Single().Status==CaseStatus.Created,"collision must not modify original owner's case");
            // Atomic write: the new patient must not survive a rejected cross-owner case.
            var third=gen.Generate(random,now);
            var collision2=new PatientCase(a.Case.CaseId,third.Patient.PatientId,CaseOrigin.Manual,now,third.Case.AgeAtCase,third.Case.Observations,[],third.Case.IncidentNodeId);
            Probe("ATOMIC_AND_SNAPSHOT",()=>Reject(()=>db.SavePatientAndCase(third.Patient,collision2)),"collision transaction rejected");
            Check("ATOMIC_AND_SNAPSHOT",db.FindPatient(third.Patient.PatientId)==null,"failed transaction rolls back new patient");
            var traffic=new TrafficController(map);
            // Speed-only change must not open other closed segments in the street.
            var street=map.Streets.First(s=>s.EdgeIds.Count>2);
            var edge=street.EdgeIds.First();
            traffic.SetSegmentClosed(edge,true);
            var before=traffic.CaptureSnapshot();
            traffic.SetStreetSpeedFactor(street.StreetId,0.25);
            var after=traffic.CaptureSnapshot();
            Check("ATOMIC_AND_SNAPSHOT",street.EdgeIds.All(id=>(before.Conditions.GetValueOrDefault(id)?.IsClosed==true)==(after.Conditions.GetValueOrDefault(id)?.IsClosed==true)),"partial closure preserved");
            traffic.ClearAll();
            Check("ATOMIC_AND_SNAPSHOT",before.Conditions.GetValueOrDefault(edge)?.IsClosed==true && !before.Graph.Edges.ContainsKey(edge) && traffic.CurrentGraph.Edges.ContainsKey(edge),"old graph and conditions stay frozen");
            SimulationEngine NewEngine()=>new(new ResourceLedger(setup.Hospitals),setup.Ambulances.Select(x=>new Ambulance(x.AmbulanceId,x.Name,x.StationNodeId)),()=>traffic.CurrentGraph,new AStarSearch(),new HeuristicOptions(HeuristicKind.Manhattan,map.MaximumSpeedMetresPerSecond),advisor,triage,id=>db.GetHistory(id),now){ActiveAmbulanceCount=3};
            var eng=NewEngine();eng.CaseChanged+=r=>{db.SavePatient(r.Patient);db.SaveCase(r.Case);};eng.HistoryRecorded+=h=>db.AddHistoryEntry(h);
            var g=gen.Generate(random,now);
            var manual=new PatientCase(Guid.NewGuid(),g.Patient.PatientId,CaseOrigin.Manual,now,g.Case.AgeAtCase,g.Case.Observations,g.Case.LabResults,g.Case.IncidentNodeId);
            if(g.Case.IncidentStreetId is Guid st)manual.SetIncidentStreet(st);
            var record=eng.AddManual(g.Patient,manual);
            for(int i=0;i<10000&&eng.HasActiveWork;i++)eng.Tick(5);
            Check("DATA_INTEGRITY",manual.Status==CaseStatus.Discharged&&db.GetHistory(g.Patient.PatientId).Entries.Count==1,"manual case closes and history saved");
            if(manual.Status==CaseStatus.Discharged){
                eng.VerifyManually(record,"D001");
                Check("DATA_INTEGRITY",db.GetCases(g.Patient.PatientId).Single().VerifiedDiseaseId=="D001","late manual verification persists case");
                Check("DATA_INTEGRITY",db.GetHistory(g.Patient.PatientId).VerifiedDiseaseIds.Contains("D001"),"late verification must update patient history");
            }
            // Exercise the exact atomic path now used by WPF for patient and case events.
            var atomic=NewEngine();
            bool completeClosureEvents = true;
            atomic.CaseChanged+=r=>{
                if(r.Case.Status==CaseStatus.Discharged)
                    completeClosureEvents &= r.Case.ClosedAtUtc.HasValue && atomic.Ledger.Allocations.All(a=>a.CaseId!=r.Case.CaseId||!a.IsActive);
                db.SavePatientAndCase(r.Patient,r.Case);
            };
            var ag=gen.Generate(random,now);
            var ac=new PatientCase(Guid.NewGuid(),ag.Patient.PatientId,CaseOrigin.Manual,now,ag.Case.AgeAtCase,ag.Case.Observations,ag.Case.LabResults,ag.Case.IncidentNodeId);
            if(ag.Case.IncidentStreetId is Guid ast)ac.SetIncidentStreet(ast);
            var ar=atomic.AddManual(ag.Patient,ac);
            for(int i=0;i<12000&&atomic.HasActiveWork;i++)atomic.Tick(5);
            Check("ATOMIC_AND_SNAPSHOT",ac.ClosedAtUtc.HasValue&&db.GetHistory(ag.Patient.PatientId).Entries.Count==1,"atomic closure saves one history");
            Check("ATOMIC_AND_SNAPSHOT",completeClosureEvents,"discharge event is complete before persistence");
            if(ac.ClosedAtUtc.HasValue){
                atomic.VerifyManually(ar,"D002");
                var history=db.GetHistory(ag.Patient.PatientId);
                Check("ATOMIC_AND_SNAPSHOT",history.Entries.Count==1&&history.VerifiedDiseaseIds.Contains("D002"),"atomic late verification updates same row");
            }
            // While a reservation exists, the game must not request the same need again.
            var gameEngine=NewEngine();
            var gg=gen.Generate(random,now);
            var gr=gameEngine.AddGenerated(gg);
            for(int i=0;i<10000&&gr.Case.Status<CaseStatus.InTransport;i++)gameEngine.Tick(5);
            if(gr.Case.ReservationRequestId.HasValue&&gr.Case.SelectedHospitalId.HasValue){
                var h=gameEngine.Ledger.Get(gr.Case.SelectedHospitalId.Value);
                var scenario=ResourceGameScenarioBuilder.Build(h,gameEngine.Ledger.Available(h.HospitalId),gameEngine.Records,[]);
                Check("ATOMIC_AND_SNAPSHOT",scenario.Scenario.Requests.All(r=>r.CaseId!=gr.Case.CaseId),"reserved case excluded from game");
            } else Check("ATOMIC_AND_SNAPSHOT",false,"reservation fixture not reached");
            var dup=NewEngine();
            var x1=gen.Generate(random,now);dup.AddGenerated(x1);
            var x2=gen.Recall(random,x1.Patient,now);
            Probe("CORE_GUARDS",()=>Reject(()=>dup.AddGenerated(x2)),"same patient second simultaneous active case through engine");
            Probe("CORE_GUARDS",()=>Reject(()=>new SimulationEngine(new ResourceLedger(setup.Hospitals),[new Ambulance(setup.Ambulances[0].AmbulanceId,"A",setup.Ambulances[0].StationNodeId),new Ambulance(setup.Ambulances[0].AmbulanceId,"B",setup.Ambulances[0].StationNodeId)],()=>map.BaseGraph,new AStarSearch(),new HeuristicOptions(HeuristicKind.Manhattan,map.MaximumSpeedMetresPerSecond),advisor,triage,_=>null,now)),"duplicate ambulance identity");
            Probe("CORE_GUARDS",()=>Reject(()=>new Patient(Guid.NewGuid(),"Future",DateOnly.FromDateTime(now.UtcDateTime).AddDays(1),PatientSex.Female,now)),"future birth date");
            Probe("CORE_GUARDS",()=>Reject(()=>new HospitalResource(int.MaxValue,0,0).Add(new HospitalResource(1,0,0))),"resource integer overflow rejected");
        }finally{if(File.Exists(file))File.Delete(file);}
    }
    static void Ui()
    {
        Console.WriteLine("UI_INIT");
        var app=new App();
        app.InitializeComponent();
        app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
        var w=new MainWindow();
        w.Show();Flush(w);
        Console.WriteLine("UI_WINDOW_SHOWN "+w.Title);
        var tabs=Find<TabControl>(w,"Tabs");
        Check("WPF_UI",tabs.Items.Count==8,"8 tabs");
        for(int i=0;i<tabs.Items.Count;i++){
            int index=i;Probe("WPF_UI",()=>{tabs.SelectedIndex=index;Flush(w);return tabs.SelectedIndex==index&&tabs.SelectedItem is TabItem;},"select tab "+i);
        }
        var sim=Find<FrameworkElement>(w,"SimulationView");tabs.SelectedIndex=0;Flush(w);
        Probe("WPF_UI",()=>{Invoke(sim,"RandomPatient_Click");Flush(w);return Find<DataGrid>(sim,"CaseGrid").Items.Count>0;},"random patient button handler");
        Probe("WPF_UI",()=>{Invoke(sim,"RandomTraffic_Click");Invoke(sim,"ClearTraffic_Click");Flush(w);return true;},"traffic controls");
        var search=Find<FrameworkElement>(w,"SearchView");tabs.SelectedIndex=1;Flush(w);
        Probe("WPF_UI",()=>{Invoke(search,"Compare_Click");var grid=Find<DataGrid>(search,"ResultGrid");if(grid.Items.Count!=5)return false;for(int i=0;i<5;i++){grid.SelectedIndex=i;Flush(w);}return true;},"5 search result rows and selected routes");
        Probe("WPF_UI",()=>{Find<ComboBox>(search,"MetricPicker").SelectedIndex=1;Find<ComboBox>(search,"HeuristicPicker").SelectedIndex=1;Invoke(search,"Compare_Click");Flush(w);return Find<DataGrid>(search,"ResultGrid").Items.Count==5;},"distance and Euclidean comparison");
        var game=Find<FrameworkElement>(w,"GameView");tabs.SelectedIndex=3;Flush(w);
        Probe("WPF_UI",()=>{Invoke(game,"Run_Click");Flush(w);return Find<DataGrid>(game,"ResultGrid").Items.Count==2;},"game results");
        var patients=Find<FrameworkElement>(w,"PatientsView");tabs.SelectedIndex=4;Flush(w);
        Probe("WPF_UI",()=>{var grid=Find<DataGrid>(patients,"PatientGrid");grid.SelectedIndex=0;Flush(w);return grid.Items.Count>=1&&Find<DataGrid>(patients,"CaseGrid").Items.Count>=1;},"saved patient selection");
        var learning=Find<FrameworkElement>(w,"LearningView");tabs.SelectedIndex=5;Flush(w);
        Probe("WPF_UI",()=>{Invoke(learning,"Learn_Click");Flush(w);return !string.IsNullOrWhiteSpace(Find<TextBlock>(learning,"NotesText").Text);},"learning UI");
        var encyclopedia=Find<FrameworkElement>(w,"EncyclopediaView");tabs.SelectedIndex=6;Flush(w);
        Probe("WPF_UI",()=>{var list=Find<ListBox>(encyclopedia,"EntryList");for(int i=0;i<list.Items.Count;i++){list.SelectedIndex=i;Flush(w);}return list.Items.Count>0&&!string.IsNullOrWhiteSpace(Find<TextBlock>(encyclopedia,"NameText").Text);},"encyclopedia entries");
        w.Close();app.Shutdown();
    }
}