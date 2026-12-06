using System;
using System.Collections.Generic;
using SmartHospital.Core.Inference;
using SmartHospital.Core.Knowledge;

namespace SmartHospital.ExpertSystem
{
    /// <summary>
    /// Çıkarım sürecindeki olguları tutan çalışma belleği.
    /// <c>Disease.PossibleDiagnosis</c> dışındaki tüm <c>Subject + Predicate</c> çiftleri
    /// tek değerlidir; çelişki durumunda ilk eklenen olgu korunur ve ezilmez.
    /// </summary>
    public class WorkingMemory
    {
        private readonly List<Fact> _facts;
        private readonly IReadOnlyList<Fact> _readOnlyFacts;

        /// <summary>
        /// Çalışma belleğinde bulunan olguların salt okunur görünümü.
        /// </summary>
        public IReadOnlyList<Fact> Facts
        {
            get { return _readOnlyFacts; }
        }

        /// <summary>
        /// İsteğe bağlı başlangıç olgularıyla çalışma belleğini oluşturur.
        /// </summary>
        public WorkingMemory(IReadOnlyList<Fact>? initialFacts = null)
        {
            _facts = new List<Fact>();
            _readOnlyFacts = _facts.AsReadOnly();

            if (initialFacts == null)
                return;

            foreach (Fact fact in initialFacts)
            {
                if (fact == null)
                    throw new ArgumentException(
                        "Başlangıç olguları null öğe içeremez.",
                        nameof(initialFacts));

                TryAdd(fact, out _);
            }
        }

        /// <summary>
        /// Verilen önermenin aynı özne, yüklem ve değerle bellekte bulunup bulunmadığını döndürür.
        /// </summary>
        public bool ContainsExact(MedicalFact proposition)
        {
            if (proposition == null)
                throw new ArgumentNullException(
                    nameof(proposition),
                    "Önerme boş olamaz.");

            foreach (Fact existing in _facts)
            {
                if (string.Equals(existing.Proposition.Subject, proposition.Subject, StringComparison.Ordinal) &&
                    string.Equals(existing.Proposition.Predicate, proposition.Predicate, StringComparison.Ordinal) &&
                    string.Equals(existing.Proposition.Value, proposition.Value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Verilen olguyu çalışma belleğine eklemeye çalışır.
        /// Aynı önerme zaten varsa eklenmez ve <paramref name="blockingFact"/> null olur.
        /// Tek değerli bir özne-yüklem çifti için farklı bir değer zaten varsa mevcut olgu korunur
        /// ve <paramref name="blockingFact"/> olarak döndürülür.
        /// </summary>
        public bool TryAdd(Fact fact, out Fact? blockingFact)
        {
            if (fact == null)
                throw new ArgumentNullException(
                    nameof(fact),
                    "Eklenecek olgu boş olamaz.");

            if (IsMultiValued(fact.Proposition))
            {
                if (ContainsExact(fact.Proposition))
                {
                    blockingFact = null;
                    return false;
                }

                _facts.Add(fact);
                blockingFact = null;
                return true;
            }

            foreach (Fact existing in _facts)
            {
                if (!string.Equals(existing.Proposition.Subject, fact.Proposition.Subject, StringComparison.Ordinal) ||
                    !string.Equals(existing.Proposition.Predicate, fact.Proposition.Predicate, StringComparison.Ordinal))
                {
                    continue;
                }

                if (string.Equals(existing.Proposition.Value, fact.Proposition.Value, StringComparison.Ordinal))
                {
                    blockingFact = null;
                    return false;
                }

                blockingFact = existing;
                return false;
            }

            _facts.Add(fact);
            blockingFact = null;
            return true;
        }

        /// <summary>
        /// Önermenin birden fazla farklı değeri aynı anda taşıyıp taşıyamayacağını döndürür.
        /// </summary>
        public static bool IsMultiValued(MedicalFact proposition)
        {
            if (proposition == null)
                throw new ArgumentNullException(
                    nameof(proposition),
                    "Önerme boş olamaz.");

            return string.Equals(proposition.Subject, "Disease", StringComparison.Ordinal) &&
                   string.Equals(proposition.Predicate, "PossibleDiagnosis", StringComparison.Ordinal);
        }
    }
}
