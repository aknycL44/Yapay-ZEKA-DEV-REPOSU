

\# Knowledge Base - Patient Test Scenarios



These scenarios contain synthetic educational data.

They are not clinically validated diagnostic cases.



\## Scenario 1 - Rule Chaining



\- Age: 42

\- SystolicBloodPressure: 120

\- DiastolicBloodPressure: 80

\- BodyTemperature: 38.2

\- ChestPain: Absent

\- LabResults: Glucose = 95 mg/dL

\- FEVER: Present

\- COUGH: Present



Expected rule structure:

R001 -> R006 -> R007



Conflict example:

R001 and R005 have equal priority.

R001 wins by RuleId.



\## Scenario 2 - Different Priorities



\- Age: 59

\- SystolicBloodPressure: 145

\- DiastolicBloodPressure: 90

\- BodyTemperature: 38.3

\- ChestPain: Present

\- LabResults: Glucose = 110 mg/dL

\- FEVER: Present

\- COUGH: Present



Conflict example:

R001 Priority = 3

R004 Priority = 5



Expected conflict winner: R004



\## Scenario 3 - Numeric Comparisons



\- Age: 70

\- SystolicBloodPressure: 158

\- DiastolicBloodPressure: 96

\- BodyTemperature: 37.2

\- ChestPain: Unknown

\- LabResults: Glucose = 175 mg/dL

\- COUGH: Absent



Purpose:

Test numeric comparison conditions for age,

blood pressure, temperature and lab results.



Expected clinical outcome:

Not defined until the rule schema and

educational thresholds are agreed upon.



