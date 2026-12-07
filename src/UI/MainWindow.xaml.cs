using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace SmartHospital.UI;

/// <summary>
/// Ana pencere: modülleri AppServices üzerinden bağlar ve sekmeleri yönetir.
/// </summary>
public partial class MainWindow : Window
{
    private readonly AppServices? services;

    public MainWindow()
    {
        InitializeComponent();
        try
        {
            services = AppServices.Create();
        }
        catch (Exception error) when (error is IOException or InvalidDataException or JsonException or ArgumentException or InvalidOperationException)
        {
            MessageBox.Show($"Başlangıç verileri yüklenemedi:\n{error.Message}", "Akıllı Hastane", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }

        SimulationView.Initialize(services);
        SearchView.Initialize(services);
        CaseView.Initialize(services);
        GameView.Initialize(services);
        PatientsView.Initialize(services);
        LearningView.Initialize(services);
        EncyclopediaView.Initialize(services);

        SimulationView.OpenCaseRequested += record =>
        {
            Tabs.SelectedItem = CaseTab;
            CaseView.ShowCase(record);
        };
        PatientsView.CaseCreated += record =>
        {
            SimulationView.Refresh(full: true);
            Tabs.SelectedIndex = 0;
        };
        services.DataChanged += () => SimulationView.Refresh(full: true);

        StatusText.Text = $"{services.Map.BaseGraph.Nodes.Count} düğüm · {services.Map.Streets.Count} sokak · {services.Setup.Hospitals.Count} hastane · " +
                          $"{services.Profiles.Count} hasta profili · {services.Catalog.Rules.Count} kural · çevrimdışı";
    }

    private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (services is null || e.Source != Tabs)
        {
            return;
        }

        if (Tabs.SelectedItem == CaseTab)
        {
            CaseView.RefreshCases();
        }
        else if (Tabs.SelectedItem == PatientsTab)
        {
            PatientsView.Reload();
        }
        else if (Tabs.SelectedItem == LearningTab)
        {
            LearningView.RefreshZones();
        }
    }
}
