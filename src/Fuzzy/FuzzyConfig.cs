using System.Collections.Generic;

namespace SmartHospital.Fuzzy
{
    public class FuzzyTermDefinition
    {
        public string Name { get; set;} = "";
        public string Shape { get; set;} = "";
        public List<double> Points { get; set;} = new List<double>();
    }

    public class FuzzyVariableDefinition
    {
        public string VariableName { get; set;} = "";
        public double Min { get; set;}
        public double Max { get; set;}
        public List<FuzzyTermDefinition> Terms { get; set;} = new List<FuzzyTermDefinition>();
    }

    public class FuzzyConditionDefinition
    {
        public string Variable { get; set;} = "";
        public string Term { get; set;} = "";
    }

    public class FuzzyRuleDefinition
    {
        public string RuleId { get; set;} = "";
        public string RuleText { get; set;} = "";
        public string Operator { get; set;} = "AND";
        public List<FuzzyConditionDefinition> Conditions { get; set;} = new List<FuzzyConditionDefinition>();
        public string OutputTerm { get; set;} = "";
    }

    public class FuzzyTriageConfig
    {
        public List<FuzzyVariableDefinition> Inputs { get; set;} = new List<FuzzyVariableDefinition>();
        public FuzzyVariableDefinition Output { get; set;} = new FuzzyVariableDefinition();
        public double SampleStep { get; set;} = 1.0;
        public List<FuzzyRuleDefinition> Rules { get; set;} = new List<FuzzyRuleDefinition>();
    }
}