using System.Globalization;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using SmartHospital.Core.Fuzzy;
using SmartHospital.Core.Navigation;
using SmartHospital.Core.Patients;

namespace SmartHospital.Persistence;

/// <summary>Öğrenmeye aktarılabilecek doğrulanmış vaka satırı.</summary>
public sealed record VerifiedCaseRow(Guid CaseId, string DiseaseId, Guid? StreetId, Guid IncidentNodeId, DateTimeOffset VerifiedAtUtc, string Source);

/// <summary>
/// SQLite kalıcılık katmanı: hasta, vaka, sağlık geçmişi ve kullanıcı risk alanları.
/// Algoritmik karar vermez; yalnızca okur ve yazar. SQL bu sınıfın dışına çıkmaz.
/// </summary>
public sealed class HospitalDatabase
{
    private static readonly object InitGate = new();
    private static bool initialised;
    private readonly string connectionString;

    public string FilePath { get; }

    public HospitalDatabase(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Veritabanı yolu boş olamaz.", nameof(filePath));
        }

        lock (InitGate)
        {
            if (!initialised)
            {
                SQLitePCL.Batteries_V2.Init();
                initialised = true;
            }
        }

        FilePath = Path.GetFullPath(filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = FilePath, Pooling = false, ForeignKeys = true }.ToString();
        EnsureSchema();
    }

    private void EnsureSchema()
    {
        Execute("""
            CREATE TABLE IF NOT EXISTS Patients (
                PatientId TEXT PRIMARY KEY,
                FullName TEXT NOT NULL,
                BirthDate TEXT NOT NULL,
                Sex INTEGER NOT NULL,
                CreatedAtUtc TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS Cases (
                CaseId TEXT PRIMARY KEY,
                PatientId TEXT NOT NULL REFERENCES Patients(PatientId),
                Origin INTEGER NOT NULL,
                CreatedAtUtc TEXT NOT NULL,
                AgeAtCase INTEGER NOT NULL,
                Systolic INTEGER NULL,
                Diastolic INTEGER NULL,
                Temperature TEXT NULL,
                Pain INTEGER NULL,
                Symptoms TEXT NOT NULL,
                Labs TEXT NOT NULL,
                IncidentNodeId TEXT NOT NULL,
                IncidentStreetId TEXT NULL,
                Status INTEGER NOT NULL,
                HospitalId TEXT NULL,
                TriagePriority INTEGER NULL,
                UrgencyScore REAL NULL,
                Suspected TEXT NOT NULL,
                VerifiedDiseaseId TEXT NULL,
                VerificationSource TEXT NULL,
                VerifiedAtUtc TEXT NULL,
                ClosedAtUtc TEXT NULL,
                LastNote TEXT NULL);
            CREATE INDEX IF NOT EXISTS IX_Cases_Patient ON Cases(PatientId);
            CREATE TABLE IF NOT EXISTS History (
                EntryId TEXT PRIMARY KEY,
                PatientId TEXT NOT NULL REFERENCES Patients(PatientId),
                SourceCaseId TEXT NULL UNIQUE REFERENCES Cases(CaseId),
                RecordedAtUtc TEXT NOT NULL,
                DiseaseId TEXT NULL,
                IsVerified INTEGER NOT NULL,
                Summary TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS RiskZones (
                ZoneId TEXT PRIMARY KEY,
                Name TEXT NOT NULL,
                Source INTEGER NOT NULL,
                X1 REAL NULL, Y1 REAL NULL, X2 REAL NULL, Y2 REAL NULL,
                StreetIds TEXT NOT NULL,
                CreatedAtUtc TEXT NOT NULL);
            """);
    }

    public void SavePatient(Patient patient) => SavePatient(patient, null, null);

    private void SavePatient(Patient patient, SqliteConnection? connection, SqliteTransaction? transaction)
    {
        ArgumentNullException.ThrowIfNull(patient);
        // Hasta kimliği sabittir; aynı ID'ye farklı doğum tarihi veya cinsiyet yazılamaz.
        int changed = ExecuteWrite(connection, transaction, """
            INSERT INTO Patients (PatientId, FullName, BirthDate, Sex, CreatedAtUtc)
            VALUES ($id, $name, $birth, $sex, $created)
            ON CONFLICT(PatientId) DO UPDATE SET FullName = excluded.FullName
            WHERE Patients.BirthDate = excluded.BirthDate AND Patients.Sex = excluded.Sex;
            """,
            ("$id", patient.PatientId.ToString()), ("$name", patient.FullName),
            ("$birth", patient.BirthDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            ("$sex", (int)patient.Sex), ("$created", Time(patient.CreatedAtUtc)));
        if (changed != 1)
            throw new InvalidOperationException("Hasta kimliği farklı bir hasta kaydına ait.");
    }

    /// <summary>Vakayı ekler veya son durumunu günceller. Gözlemler ve kimlikler değişmez.</summary>
    public void SaveCase(PatientCase patientCase) => SaveCase(patientCase, null, null);

    private void SaveCase(PatientCase patientCase, SqliteConnection? connection, SqliteTransaction? transaction)
    {
        ArgumentNullException.ThrowIfNull(patientCase);
        VitalSigns vitals = patientCase.Observations;
        // Çakışma denetimi aynı SQL ifadesinde yapılır; kontrol ve yazma arasında yarış oluşmaz.
        int changed = ExecuteWrite(connection, transaction, """
            INSERT INTO Cases (CaseId, PatientId, Origin, CreatedAtUtc, AgeAtCase, Systolic, Diastolic, Temperature, Pain,
                Symptoms, Labs, IncidentNodeId, IncidentStreetId, Status, HospitalId, TriagePriority, UrgencyScore, Suspected,
                VerifiedDiseaseId, VerificationSource, VerifiedAtUtc, ClosedAtUtc, LastNote)
            VALUES ($id, $patient, $origin, $created, $age, $sys, $dia, $temp, $pain, $symptoms, $labs, $node, $street, $status,
                $hospital, $priority, $urgency, $suspected, $verified, $source, $verifiedAt, $closed, $note)
            ON CONFLICT(CaseId) DO UPDATE SET
                IncidentStreetId = excluded.IncidentStreetId, Status = excluded.Status, HospitalId = excluded.HospitalId,
                TriagePriority = excluded.TriagePriority, UrgencyScore = excluded.UrgencyScore, Suspected = excluded.Suspected,
                VerifiedDiseaseId = excluded.VerifiedDiseaseId, VerificationSource = excluded.VerificationSource,
                VerifiedAtUtc = excluded.VerifiedAtUtc, ClosedAtUtc = excluded.ClosedAtUtc, LastNote = excluded.LastNote
            WHERE Cases.PatientId = excluded.PatientId AND Cases.Origin = excluded.Origin
                AND Cases.CreatedAtUtc = excluded.CreatedAtUtc AND Cases.AgeAtCase = excluded.AgeAtCase
                AND Cases.IncidentNodeId = excluded.IncidentNodeId
                AND Cases.Systolic IS excluded.Systolic AND Cases.Diastolic IS excluded.Diastolic
                AND Cases.Temperature IS excluded.Temperature AND Cases.Pain IS excluded.Pain
                AND Cases.Symptoms = excluded.Symptoms;
            """,
            ("$id", patientCase.CaseId.ToString()), ("$patient", patientCase.PatientId.ToString()),
            ("$origin", (int)patientCase.Origin), ("$created", Time(patientCase.CreatedAtUtc)), ("$age", patientCase.AgeAtCase),
            ("$sys", vitals.SystolicBloodPressure), ("$dia", vitals.DiastolicBloodPressure),
            ("$temp", vitals.BodyTemperature?.ToString(CultureInfo.InvariantCulture)), ("$pain", vitals.PainScore),
            ("$symptoms", JsonSerializer.Serialize(vitals.Symptoms.ToDictionary(s => s.SymptomCode, s => s.Status.ToString()))),
            ("$labs", JsonSerializer.Serialize(patientCase.LabResults.Select(l => new LabRow(l.LabCode, l.Value.ToString(CultureInfo.InvariantCulture), l.Unit)))),
            ("$node", patientCase.IncidentNodeId.ToString()), ("$street", patientCase.IncidentStreetId?.ToString()),
            ("$status", (int)patientCase.Status), ("$hospital", patientCase.SelectedHospitalId?.ToString()),
            ("$priority", patientCase.TriagePriority is { } p ? (int)p : null), ("$urgency", patientCase.UrgencyScore),
            ("$suspected", string.Join(';', patientCase.SuspectedDiseaseIds)),
            ("$verified", patientCase.VerifiedDiseaseId), ("$source", patientCase.VerificationSource),
            ("$verifiedAt", patientCase.VerifiedAtUtc is { } v ? Time(v) : null),
            ("$closed", patientCase.ClosedAtUtc is { } c ? Time(c) : null), ("$note", patientCase.LastNote));
        if (changed != 1)
            throw new InvalidOperationException("Vaka kimliği farklı veya değişmez alanları uyuşmayan bir kayda ait.");
    }

    /// <summary>Hasta, vaka ve kapanış geçmişini tek işlemde kaydeder. Hata halinde tamamı geri alınır.</summary>
    public void SavePatientAndCase(Patient patient, PatientCase patientCase)
    {
        ArgumentNullException.ThrowIfNull(patient);
        ArgumentNullException.ThrowIfNull(patientCase);
        if (patient.PatientId != patientCase.PatientId)
            throw new ArgumentException("Hasta ve vaka kimliği eşleşmiyor.");

        using SqliteConnection connection = Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        SavePatient(patient, connection, transaction);
        SaveCase(patientCase, connection, transaction);
        if (patientCase.Status == CaseStatus.Discharged && patientCase.ClosedAtUtc is { } closed)
        {
            string? disease = patientCase.VerifiedDiseaseId;
            string summary = disease is null
                ? $"Taburcu — doğrulanmış tanı yok; çıkarım önerileri: {string.Join(", ", patientCase.SuspectedDiseaseIds)}"
                : $"Doğrulanmış tanı {disease} ({patientCase.VerificationSource})";
            var entry = new MedicalHistoryEntry(Guid.NewGuid(), patient.PatientId, patientCase.CaseId,
                patientCase.VerifiedAtUtc ?? closed, disease, disease is not null, summary);
            AddHistoryEntry(entry, connection, transaction);
        }
        transaction.Commit();
    }

    /// <summary>Geçmişi ekler; doğrulanmamış kayıt sonradan doğrulanabilir, ikinci kayıt açılmaz.</summary>
    public bool AddHistoryEntry(MedicalHistoryEntry entry) => AddHistoryEntry(entry, null, null);

    private bool AddHistoryEntry(MedicalHistoryEntry entry, SqliteConnection? connection, SqliteTransaction? transaction)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.SourceCaseId is { } caseId)
        {
            string? owner = ScalarRead(connection, transaction, "SELECT PatientId FROM Cases WHERE CaseId = $id", ("$id", caseId.ToString())) as string;
            if (owner is not null && Guid.Parse(owner) != entry.PatientId)
            {
                throw new InvalidOperationException("Geçmiş kaydının kaynak vakası aynı hastaya ait olmalıdır.");
            }
        }

        // Aynı vakadan ikinci geçmiş satırı açma; yalnızca doğrulanmamıştan doğrulanmışa yükselt.
        int changed = ExecuteWrite(connection, transaction, """
            INSERT OR IGNORE INTO History (EntryId, PatientId, SourceCaseId, RecordedAtUtc, DiseaseId, IsVerified, Summary)
            VALUES ($id, $patient, $case, $recorded, $disease, $verified, $summary)
            ON CONFLICT(SourceCaseId) DO UPDATE SET RecordedAtUtc = excluded.RecordedAtUtc,
                DiseaseId = excluded.DiseaseId, IsVerified = excluded.IsVerified, Summary = excluded.Summary
            WHERE History.PatientId = excluded.PatientId AND History.IsVerified = 0 AND excluded.IsVerified = 1;
            """,
            ("$id", entry.EntryId.ToString()), ("$patient", entry.PatientId.ToString()), ("$case", entry.SourceCaseId?.ToString()),
            ("$recorded", Time(entry.RecordedAtUtc)), ("$disease", entry.DiseaseId), ("$verified", entry.IsVerified ? 1 : 0),
            ("$summary", entry.Summary));
        return changed > 0;
    }

    public IReadOnlyList<Patient> GetPatients()
    {
        var list = new List<Patient>();
        Query("SELECT PatientId, FullName, BirthDate, Sex, CreatedAtUtc FROM Patients ORDER BY FullName", reader =>
            list.Add(new Patient(Guid.Parse(reader.GetString(0)), reader.GetString(1),
                DateOnly.ParseExact(reader.GetString(2), "yyyy-MM-dd", CultureInfo.InvariantCulture),
                (PatientSex)reader.GetInt32(3), ParseTime(reader.GetString(4)))));
        return list;
    }

    public Patient? FindPatient(Guid patientId) => GetPatients().FirstOrDefault(p => p.PatientId == patientId);

    public IReadOnlyList<PatientCase> GetCases(Guid? patientId = null)
    {
        var list = new List<PatientCase>();
        string sql = "SELECT * FROM Cases" + (patientId is null ? string.Empty : " WHERE PatientId = $patient") + " ORDER BY CreatedAtUtc";
        Query(sql, reader => list.Add(ReadCase(reader)), patientId is null ? [] : [("$patient", patientId.Value.ToString())]);
        return list;
    }

    public MedicalHistory GetHistory(Guid patientId)
    {
        var entries = new List<MedicalHistoryEntry>();
        Query("SELECT EntryId, PatientId, SourceCaseId, RecordedAtUtc, DiseaseId, IsVerified, Summary FROM History WHERE PatientId = $id",
            reader => entries.Add(new MedicalHistoryEntry(
                Guid.Parse(reader.GetString(0)), Guid.Parse(reader.GetString(1)),
                reader.IsDBNull(2) ? null : Guid.Parse(reader.GetString(2)), ParseTime(reader.GetString(3)),
                reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetInt32(5) == 1, reader.GetString(6))),
            ("$id", patientId.ToString()));
        return new MedicalHistory(patientId, entries);
    }

    /// <summary>Yalnızca doğrulanmış tanısı ve doğrulama kaynağı olan kapanmış vakalar.</summary>
    public IReadOnlyList<VerifiedCaseRow> GetVerifiedCases()
    {
        var list = new List<VerifiedCaseRow>();
        Query("""
            SELECT CaseId, VerifiedDiseaseId, IncidentStreetId, IncidentNodeId, VerifiedAtUtc, VerificationSource
            FROM Cases WHERE Status = $discharged AND ClosedAtUtc IS NOT NULL
                AND VerifiedDiseaseId IS NOT NULL AND VerificationSource IS NOT NULL AND VerifiedAtUtc IS NOT NULL
            """,
            reader => list.Add(new VerifiedCaseRow(Guid.Parse(reader.GetString(0)), reader.GetString(1),
                reader.IsDBNull(2) ? null : Guid.Parse(reader.GetString(2)), Guid.Parse(reader.GetString(3)),
                ParseTime(reader.GetString(4)), reader.GetString(5))),
            ("$discharged", (int)CaseStatus.Discharged));
        return list;
    }

    public void SaveRiskZone(RiskZone zone)
    {
        ArgumentNullException.ThrowIfNull(zone);
        if (zone.Source != RiskZoneSource.UserDefined)
        {
            throw new InvalidOperationException("Yalnızca kullanıcının çizdiği risk alanları kalıcı olarak saklanır.");
        }

        Execute("""
            INSERT OR REPLACE INTO RiskZones (ZoneId, Name, Source, X1, Y1, X2, Y2, StreetIds, CreatedAtUtc)
            VALUES ($id, $name, $source, $x1, $y1, $x2, $y2, $streets, $created);
            """,
            ("$id", zone.ZoneId.ToString()), ("$name", zone.Name), ("$source", (int)zone.Source),
            ("$x1", zone.Corner1?.XMetres), ("$y1", zone.Corner1?.YMetres), ("$x2", zone.Corner2?.XMetres), ("$y2", zone.Corner2?.YMetres),
            ("$streets", string.Join(';', zone.StreetIds)), ("$created", Time(zone.CreatedAtUtc)));
    }

    public void DeleteRiskZone(Guid zoneId) =>
        Execute("DELETE FROM RiskZones WHERE ZoneId = $id", ("$id", zoneId.ToString()));

    public IReadOnlyList<RiskZone> GetUserRiskZones()
    {
        var list = new List<RiskZone>();
        Query("SELECT ZoneId, Name, X1, Y1, X2, Y2, StreetIds, CreatedAtUtc FROM RiskZones WHERE Source = 0", reader =>
        {
            MapPoint? a = reader.IsDBNull(2) ? null : new MapPoint(reader.GetDouble(2), reader.GetDouble(3));
            MapPoint? b = reader.IsDBNull(4) ? null : new MapPoint(reader.GetDouble(4), reader.GetDouble(5));
            Guid[] streets = reader.GetString(6).Split(';', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray();
            list.Add(new RiskZone(Guid.Parse(reader.GetString(0)), reader.GetString(1), RiskZoneSource.UserDefined, a, b, streets,
                ParseTime(reader.GetString(7))));
        });
        return list;
    }

    public (int Patients, int Cases, int History) Counts() => (
        Convert.ToInt32(Scalar("SELECT COUNT(*) FROM Patients")),
        Convert.ToInt32(Scalar("SELECT COUNT(*) FROM Cases")),
        Convert.ToInt32(Scalar("SELECT COUNT(*) FROM History")));

    private static PatientCase ReadCase(SqliteDataReader r)
    {
        int Ordinal(string name) => r.GetOrdinal(name);
        string? Text(string name) => r.IsDBNull(Ordinal(name)) ? null : r.GetString(Ordinal(name));
        int? Int(string name) => r.IsDBNull(Ordinal(name)) ? null : r.GetInt32(Ordinal(name));

        Dictionary<string, string> symptomMap = JsonSerializer.Deserialize<Dictionary<string, string>>(Text("Symptoms")!) ?? [];
        var symptoms = symptomMap.Select(pair => new SymptomObservation(pair.Key, Enum.Parse<SymptomStatus>(pair.Value))).ToList();
        LabRow[] labs = JsonSerializer.Deserialize<LabRow[]>(Text("Labs")!) ?? [];
        var vitals = new VitalSigns(Int("Systolic"), Int("Diastolic"),
            Text("Temperature") is { } t ? decimal.Parse(t, CultureInfo.InvariantCulture) : null, Int("Pain"), symptoms);

        return PatientCase.Restore(
            Guid.Parse(Text("CaseId")!), Guid.Parse(Text("PatientId")!), (CaseOrigin)Int("Origin")!.Value, ParseTime(Text("CreatedAtUtc")!),
            Int("AgeAtCase")!.Value, vitals,
            labs.Select(l => new LabResult(l.Code, decimal.Parse(l.Value, CultureInfo.InvariantCulture), l.Unit)),
            Guid.Parse(Text("IncidentNodeId")!), Text("IncidentStreetId") is { } s ? Guid.Parse(s) : null,
            (CaseStatus)Int("Status")!.Value, Text("HospitalId") is { } h ? Guid.Parse(h) : null,
            Int("TriagePriority") is { } p ? (TriagePriority)p : null,
            r.IsDBNull(Ordinal("UrgencyScore")) ? null : r.GetDouble(Ordinal("UrgencyScore")),
            Text("Suspected")!.Split(';', StringSplitOptions.RemoveEmptyEntries),
            Text("VerifiedDiseaseId"), Text("VerificationSource"),
            Text("VerifiedAtUtc") is { } va ? ParseTime(va) : null, Text("ClosedAtUtc") is { } ca ? ParseTime(ca) : null,
            Text("LastNote"));
    }

    private sealed record LabRow(string Code, string Value, string Unit);

    private static string Time(DateTimeOffset value) => value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    private static DateTimeOffset ParseTime(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    private int ExecuteWrite(SqliteConnection? connection, SqliteTransaction? transaction, string sql,
        params (string Name, object? Value)[] parameters)
    {
        if (connection is null)
            return Execute(sql, parameters);
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        Bind(command, parameters);
        return command.ExecuteNonQuery();
    }

    private object? ScalarRead(SqliteConnection? connection, SqliteTransaction? transaction, string sql,
        params (string Name, object? Value)[] parameters)
    {
        if (connection is null)
            return Scalar(sql, parameters);
        using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        Bind(command, parameters);
        return command.ExecuteScalar();
    }

    private int Execute(string sql, params (string Name, object? Value)[] parameters)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        Bind(command, parameters);
        return command.ExecuteNonQuery();
    }

    private object? Scalar(string sql, params (string Name, object? Value)[] parameters)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        Bind(command, parameters);
        return command.ExecuteScalar();
    }

    private void Query(string sql, Action<SqliteDataReader> read, params (string Name, object? Value)[] parameters)
    {
        using SqliteConnection connection = Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        Bind(command, parameters);
        using SqliteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            read(reader);
        }
    }

    private static void Bind(SqliteCommand command, (string Name, object? Value)[] parameters)
    {
        foreach ((string name, object? value) in parameters)
        {
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        }
    }
}
