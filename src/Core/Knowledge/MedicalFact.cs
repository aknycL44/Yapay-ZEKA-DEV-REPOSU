using System;

namespace SmartHospital.Core.Knowledge
{
    public class MedicalFact
    {
        public string Subject { get; }
        public string Predicate { get; }
        public string Value { get; }

        public MedicalFact(string subject, string predicate, string value)
        {
            if (string.IsNullOrWhiteSpace(subject))
                throw new ArgumentException("Subject cannot be empty.");

            if (string.IsNullOrWhiteSpace(predicate))
                throw new ArgumentException("Predicate cannot be empty.");

            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value cannot be empty.");

            Subject = subject.Trim();
            Predicate = predicate.Trim();
            Value = value.Trim();
        }
    }
}