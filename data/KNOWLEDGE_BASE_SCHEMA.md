

\# Knowledge Base - Integration Contract



\## Role 7 / Role 8



Role 7 provides the medical facts, rule definitions,

catalog validation and conflict resolution.



Role 8 implements rule evaluation, forward/backward

chaining and explanation traces.



\## Catalog Location



data/medical-knowledge.json



The catalog currently contains 3 diseases and 11 rules.



\## MedicalFact Structure



\- Subject: string

\- Predicate: string

\- Value: string

\- Operator: optional string



\## Supported Conditions



\### Status



{

&#x20; "Subject": "CHEST\_PAIN",

&#x20; "Predicate": "Status",

&#x20; "Value": "Present"

}



Possible symptom states:

\- Unknown

\- Present

\- Absent



Unknown must not be treated as Absent.



\### Numeric Comparison



{

&#x20; "Subject": "BodyTemperature",

&#x20; "Predicate": "Comparison",

&#x20; "Operator": ">=",

&#x20; "Value": "38.0"

}



Supported operators:

>, >=, <, <=, ==, !=



Numeric values use invariant decimal formatting.

Rule 8's inference engine evaluates comparisons.



\## Numeric Input Names



\- Age

\- BodyTemperature

\- SystolicBloodPressure

\- DiastolicBloodPressure

\- Lab.GlucoseMgDl



The mapping of laboratory input data to

Lab.GlucoseMgDl still requires integration.



\## Rule Evaluation



All conditions in a rule must be satisfied

before its conclusion can be inferred.



A derived conclusion can be used as a condition

for another rule.



Example chain:



R008 -> R001 -> R006 -> R007



BodyTemperature >= 38.0

\-> FEVER Present

\-> PossibleDiagnosis D001

\-> NeedsClinicalReview

\-> ClinicalReview referral



This is an educational example, not a

clinically validated diagnostic pathway.



\## Conflict Resolution



Use MedicalRule.ResolveConflict.



1\. Higher Priority wins.

2\. If priorities are equal, the lexicographically

&#x20;  smaller RuleId wins using string.CompareOrdinal.

3\. RuleId values use fixed-width identifiers:

&#x20;  R001, R002, etc.



Role 8 records candidate rules and the

selection reason in the explanation trace.



\## Catalog Validation



Use MedicalKnowledgeCatalogValidator.Validate(json).



Validation rejects:

\- Duplicate DiseaseId

\- Duplicate RuleId

\- Disease conclusions referencing unknown DiseaseId



The JSON loading component must invoke validation.

File loading and model deserialization are not

implemented by this validator.



\## Testing



Run from the repository root:



dotnet run --project tests/KnowledgeSmokeTest/KnowledgeSmokeTest.csproj -- data/medical-knowledge.json



13 independent smoke checks passed on December 3, 2026.



See tests/KnowledgeSmokeTest/test-results.txt.



End-to-end inference integration is not yet tested.



\## Important



All medical rules and thresholds are synthetic

educational examples, not clinical recommendations.



