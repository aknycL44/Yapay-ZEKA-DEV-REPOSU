
# Knowledge Base - Independent Acceptance Tests

## Purpose

Independent tests for the Role 7 medical knowledge base.

All medical examples are synthetic and educational.
They are not clinically validated.

## How to Run

Run from the repository root:

dotnet run --project tests/KnowledgeSmokeTest/KnowledgeSmokeTest.csproj -- data/medical-knowledge.json

## Test Results

13/13 tests passed on December 3, 2026.

### Catalog Validation

1. Valid catalog
2. Duplicate DiseaseId detection
3. Duplicate RuleId detection
4. Invalid disease reference detection

### Conflict Resolution

5. Higher-priority rule selection
6. Deterministic RuleId tie-breaking

### Read-Only Collections

7. Conditions collection protection
8. Symptoms collection protection

### Comparison Validation

9. Valid numeric comparison
10. Invalid operator rejection
11. Non-numeric value rejection
12. Operator on status rejection
13. Validation of five catalog comparison conditions

## Knowledge Base

The catalog currently contains:
- 3 diseases
- 11 rules
- 5 numeric comparison conditions

Rule chain structure:

R008 -> R001 -> R006 -> R007

The rule-chain structure is defined in the catalog.
End-to-end inference execution is not yet tested.

## Evidence

See test-results.txt for the recorded test output.

See patient-scenarios.md for synthetic patient scenarios.

## Responsibility

Role 7 provides the knowledge base, rule definitions,
catalog validation and conflict resolution.

Role 8 implements inference execution and explanations.

Numeric comparison execution and integration
remain pending.
