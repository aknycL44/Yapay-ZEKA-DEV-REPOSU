

\# Knowledge Base - Independent Acceptance Tests



\## Purpose



This project tests the Role 7 knowledge base independently

from the inference engine.



\## How to Run



Run the following command from the repository root:



```powershell

dotnet run --project ".\\tests\\KnowledgeSmokeTest\\KnowledgeSmokeTest.csproj" -- ".\\data\\medical-knowledge.json"

```



\## Implemented Tests



1\. Valid JSON catalog

2\. Duplicate DiseaseId detection

3\. Duplicate RuleId detection

4\. Invalid disease reference detection

5\. Higher-priority rule selection

6\. Deterministic RuleId tie-breaking

7\. Read-only Conditions collection

8\. Read-only Symptoms collection



\## Results



All 8 tests passed on December 3, 2026.



See test-results.txt for the recorded output.



\## Additional Scenarios



See patient-scenarios.md for synthetic patient examples.



The catalog includes a rule chain:

R001 -> R006 -> R007



The chain structure has been checked separately.

End-to-end inference execution is not yet tested.



\## Scope



These tests cover the knowledge base models,

catalog validation and conflict resolution.



Forward/backward chaining and explanation generation

belong to Role 8.



All medical examples are synthetic and educational.

They are not clinically validated.



