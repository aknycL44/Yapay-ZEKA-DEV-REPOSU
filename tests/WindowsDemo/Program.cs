using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SmartHospital.UI;
using SmartHospital.UI.Views;
using SmartHospital.Core.Patients;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Simulation;
using SmartHospital.Simulation;

internal static class Program
{
    static T Find<T>(FrameworkElement root,string name) where T:class =>
        root.FindName(name) as T ?? throw new InvalidOperationException(name);
    static void Click(FrameworkElement root,string method) =>
        (root.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic) ?? throw new MissingMethodException(method))
        .Invoke(root,new object[]{root,new RoutedEventArgs()});
    static void Flush(Window w){w.UpdateLayout();w.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);w.UpdateLayout();}
    static string folder="";
    static int captures;
    static void Capture(Window w,string name){
        Flush(w);
        var bmp=new RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth),(int)Math.Ceiling(w.ActualHeight),96,96,PixelFormats.Pbgra32);
        bmp.Render(w);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
        using var stream=File.Create(Path.Combine(folder,name+".png"));png.Save(stream);
        Console.WriteLine("CAPTURE "+name);captures++;
    }
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);Console.WriteLine("DEMO_PASS "+message);}
    [STAThread]
    static int Main(string[] args){
        Console.OutputEncoding=Encoding.UTF8;
        folder=Path.GetFullPath(args[0]);Directory.CreateDirectory(folder);
        var app=new App();app.InitializeComponent();app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
        var w=new MainWindow();w.WindowState=WindowState.Normal;w.Width=1500;w.Height=940;w.Left=0;w.Top=0;w.Show();Flush(w);
        var services=(AppServices)(typeof(MainWindow).GetField("services",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(w) ?? throw new InvalidOperationException("Startup"));
        var engine=services.Engine;
        var tabs=Find<TabControl>(w,"Tabs");
        var sim=Find<SimulationView>(w,"SimulationView");
        var caseView=Find<CaseView>(w,"CaseView");
        var search=Find<SearchView>(w,"SearchView");
        var game=Find<GameView>(w,"GameView");
        var patients=Find<PatientsView>(w,"PatientsView");
        var learning=Find<LearningView>(w,"LearningView");
        Require(tabs.Items.Count==8,"8 tabs");
        Capture(w,"01-start");
        // Use a real manual-entry dialog and its own validation / submit handler.
        var manual=new ManualCaseWindow(services){Owner=w};
        var formTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        formTimer.Tick+=(_,_)=>{
            formTimer.Stop();
            Find<TextBox>(manual,"NameBox").Text="Demo Hasta";
            Find<TextBox>(manual,"AgeBox").Text="45";
            Find<TextBox>(manual,"TemperatureBox").Text="38,4";
            Find<TextBox>(manual,"GlucoseBox").Text="195";
            Click(manual,"Create_Click");
            if(manual.Result is null){Console.WriteLine("MANUAL_ERROR "+Find<TextBlock>(manual,"ErrorText").Text);manual.Close();}
        };
        formTimer.Start();manual.ShowDialog();
        Require(manual.Result.HasValue,"manual dialog validation and case creation");
        var result=manual.Result!.Value;
        var primary=engine.AddManual(result.Patient,result.Case);
        for(int i=0;i<5;i++)engine.AddGenerated(services.Generator.Generate(new Random(20261207+i),engine.NowUtc));
        engine.ActiveAmbulanceCount=3;
        var states=new HashSet<CaseStatus>{primary.Case.Status};
        engine.CaseChanged+=r=>{if(r.Case.CaseId==primary.Case.CaseId)states.Add(r.Case.Status);};
        for(int i=0;i<12000 && primary.Case.Status<CaseStatus.InTransport;i++)engine.Tick(5);
        Require(primary.Case.Status==CaseStatus.InTransport,"manual patient transported");
        Require(primary.Inference!=null && primary.Triage!=null && primary.Selection?.Succeeded==true,"inference triage hospital selection");
        sim.Refresh(true);Capture(w,"02-ambulance-transport");
        tabs.SelectedIndex=1;Click(search,"Compare_Click");Flush(w);
        var grid=Find<DataGrid>(search,"ResultGrid");Require(grid.Items.Count==5,"five search algorithms");
        grid.SelectedIndex=4;Capture(w,"03-search");
        var searchRows=grid.Items.Cast<object>().Select(r=>r.ToString()).ToArray();
        tabs.SelectedIndex=2;caseView.ShowCase(primary);Capture(w,"04-case-analysis");
        tabs.SelectedIndex=3;Click(game,"Run_Click");Capture(w,"05-game");
        string gameText=Find<TextBlock>(game,"SummaryText").Text;
        Require(Find<DataGrid>(game,"ResultGrid").Items.Count==2,"Minimax and AlphaBeta");
        services.Traffic.RandomizeCongestion(new Random(730),5);
        for(int i=0;i<12000&&engine.HasActiveWork;i++)engine.Tick(5);
        Require(engine.Records.All(r=>r.Case.ClosedAtUtc.HasValue),"all six cases discharged");
        Require(states.Count==11,"manual case all eleven lifecycle states");
        engine.VerifyManually(primary,"D001");
        Require(services.Database.GetHistory(primary.Patient.PatientId).VerifiedDiseaseIds.Contains("D001"),"late verification stored");
        Require(engine.Ledger.Allocations.All(a=>!a.IsActive),"all reservations released");
        Require(services.PersistenceWarning==null,"no database warning");
        tabs.SelectedIndex=0;sim.Refresh(true);Capture(w,"06-completed");
        tabs.SelectedIndex=4;patients.Reload();Find<DataGrid>(patients,"PatientGrid").SelectedIndex=0;Capture(w,"07-patients");
        tabs.SelectedIndex=5;Click(learning,"Learn_Click");Capture(w,"08-learning");
        Require(services.LastLearning?.VerifiedCaseCount>=1,"learning from closed verified cases");
        tabs.SelectedIndex=6;Capture(w,"09-encyclopedia");
        tabs.SelectedIndex=7;Capture(w,"10-PEAS");
        var summary=new {
          Source="e665f21027a8cea0f0facc25c4739bd198a9465a",
          Cases=engine.Records.Count,Closed=engine.Records.Count(r=>r.Case.ClosedAtUtc.HasValue),
          States=states.Order().Select(CaseStatusRules.DisplayName).ToArray(),
          Patient=primary.Patient.FullName,Hospital=services.HospitalName(primary.Case.SelectedHospitalId),
          Score=primary.Triage!.UrgencyScore,Priority=primary.Triage.Priority.ToString(),
          InferenceSteps=primary.Inference!.Steps.Count,Hypotheses=primary.Inference.Hypotheses.Select(h=>h.DiseaseId),
          SearchRows=searchRows,Game=gameText,
          Learned=services.LastLearning!.VerifiedCaseCount,
          ActiveAllocations=engine.Ledger.Allocations.Count(a=>a.IsActive),
          SimulationSeconds=engine.SimulationSeconds,Captures=captures
        };
        string json=JsonSerializer.Serialize(summary,new JsonSerializerOptions{WriteIndented=true});
        File.WriteAllText(Path.Combine(folder,"demo-summary.json"),json,Encoding.UTF8);
        Console.WriteLine("DEMO_SUMMARY "+JsonSerializer.Serialize(summary));w.Close();app.Shutdown();return 0;
    }
}