# Sync to Dynamics 365: custom automation step

A custom automation **action** that sends a contact to Microsoft Dynamics 365 as a lead or contact, and a
custom **condition** that branches on how the sync went. The CRM is **simulated**: no request leaves the
application. Everything else (consent check, mapping, duplicate handling, outcome recording, branching)
is real and is the part to learn from.

- Code: `src/TrainingGuides.Admin/Automation/CrmSync/`
- Xperience version: 31.9.1
- Demo process (CI repository): *Custom step: Sync to CRM*, disabled by default
- Tests: `src/TrainingGuides.Admin.Tests/Automation/CrmSync/`

Read this document before you change the step, copy it into another project, or replace the simulated
client with a real one. Class-level detail lives in the XML comments of each file.

## How the action works

`SyncContactToDynamicsAction.Execute` runs five phases in order:

| Phase | Class | What it does |
|---|---|---|
| Guard | `SyncContactToDynamicsAction` | Ends with `Skipped` when sync is disabled, the contact has no e-mail address, or consent is required and missing. |
| Gather | `CrmSyncSubjectGatherer` | Reads the consent, the form submission that started the process, the selected contact fields, and the activity summary. Read-only. |
| Build | `DynamicsRecordBuilder` | Pure function: `CrmSyncSubject` + step properties → `DynamicsRecord` (attribute names from `DynamicsSchema` in `DynamicsRecord.cs`). |
| Send | `ICrmClient` → `SimulatedDynamicsCrmClient` | Upserts the record. A `CrmClientException` becomes the `Failed` outcome; any other exception is a bug and propagates. |
| Record | `SyncContactToDynamicsAction.Record` | Writes the outcome to every store (see below). Runs on every exit path, including the guard's. |

Before sending, the action logs the payload through `DynamicsPayloadRedactor`, which keeps attribute
names, option set codes and value lengths, and replaces personal values with a marker.

## The outcome contract

The action produces one of four results (`CrmSyncResults`): `Created`, `Updated`, `Skipped` (a decision
the step made; retrying won't change it) and `Failed` (the CRM refused; worth a retry).

`Record` writes the result to:

| Store | Content | Scope |
|---|---|---|
| Process data, `CrmSyncResultData` | Result, record ID, record type, attempt time (UTC), reason | This process instance; the latest sync step overwrites earlier ones |
| Contact field `TrainingGuidesContactCrmSyncStatus` | Result, on every attempt | The contact, across all processes |
| Contact fields `TrainingGuidesContactCrmRecordId`, `TrainingGuidesContactCrmSyncedOn` | Record ID, time (server local) | Written on success only, so a failed attempt keeps the pointer to the existing CRM record |
| Activity `crm-sync` | Result as the activity title and value | Only when *Record this sync in the contact's activity log* is on |
| Event log | Information on success, warning with the reason otherwise | – |

The **CRM sync result is** condition (`CrmSyncResultCondition`) reads one store, picked by *Judge by*:

- **The last sync step in this process** (default): reads the process data. Use it for a retry branch.
  When no sync step has run in this process yet, it logs a warning and returns false.
- **The contact's record right now**: reads `TrainingGuidesContactCrmSyncStatus`. Use it to ask whether
  the person is in the CRM at all, however they got there.

*The sync* picks the result to test: *Reached Dynamics* (`Created` or `Updated`) or one exact result.
Everything else, including "no result", takes the false branch, and so does a condition that throws or
times out. With *Reached Dynamics*, false means "retry", which is the safe default.

## Setup

In this repository, a continuous integration restore of `TrainingGuides.Web` creates all the data
below. When you copy the step into another project, create it yourself:

| Object | Where | Details |
|---|---|---|
| Contact fields | *Contact management* → Contact class | `TrainingGuidesContactCrmSyncStatus` (text, 20), `TrainingGuidesContactCrmRecordId` (text, 100), `TrainingGuidesContactCrmSyncedOn` (date and time). Field names are constants in `CrmSyncResults`. Show them in the read-only contact UI forms only; the step owns their values. |
| Activity type | *Contact management* → Activity types | Code name `crm-sync` (`CrmSyncActivityLogger.ACTIVITY_TYPE`), enabled |
| Consent | *Data protection* → Consents | `TrainingGuides.CrmConsent`. `CrmConsentInstaller` creates it on startup when it is missing. |
| Consent field | The form that starts the process | A consent agreement field for `TrainingGuides.CrmConsent` |
| Optional contact field | Contact class | `TrainingGuidesContactInterest` (text, 200, caption *Interest*), used by the demo process to show *Include contact fields* |
| Configuration | `appsettings.json` | Section `TrainingGuides:CrmSyncAutomation` (below) |
| Services | `ServiceCollectionExtensions.cs` in `TrainingGuides.Admin` | The `CrmSync` block, plus `TimeProvider.System` |

Give every custom contact field a caption: the *Include contact fields* selector and the CRM record show
the caption, and fall back to the column name without one.

### Configuration

`TrainingGuides:CrmSyncAutomation` in `src/TrainingGuides.Web/appsettings.json`.
`CrmSyncAutomationOptionsValidator` checks it on startup, so an invalid value stops the application with
a message naming the key.

| Key | Purpose |
|---|---|
| `Enabled` | `false` makes every sync step end with `Skipped`. Use it to switch the integration off per environment. |
| `OrganizationUrl` | Dynamics organization. Unused by the simulator; kept for a real client. |
| `MarketingConsentCodeName` | Consent the step checks. Required. |
| `OwningTeams` | Options of the step's *Assign to* drop-down. |
| `Simulation:LatencyMs` | Simulated response time. |
| `Simulation:ExistingRecordRatePercent` | Share of contacts the simulator treats as already in the CRM (0–100). |
| `Simulation:FailureRatePercent` | Share of calls that fail (0–100). Set to 100 to exercise the retry branch. |

The section holds no credentials. A real client reads them from user secrets or a key vault.

## Try it

1. Restore the CI repository, then enable the process *Custom step: Sync to CRM* in *Automation*.
2. Submit the *Content preference* form (the process's Form submission trigger) on the live site as a
   visitor who agrees to `TrainingGuides.CrmConsent`.
3. Check the outcome:
   - the contact's *CRM* fields
   - the `crm-sync` activity on the contact's timeline
   - the redacted payload entry in the event log
4. Set `Simulation:FailureRatePercent` to `100`, restart, and submit again to follow the failure and
   retry branch. Set it back to `0` afterwards.

## Changing the step

| Goal | Change |
|---|---|
| Send another contact value | Pick it in the step's *Include contact fields*: no code. It arrives in `tg_contactdetails` as a `Label: value` line. |
| Map a value to its own Dynamics attribute | Add the attribute to `DynamicsSchema`, set it in `DynamicsRecordBuilder.Build`, add it to the redactor's personal attributes when it identifies a person, and exclude the source field in `ContactFieldCatalog`. |
| Add a step setting | Add a property to `SyncContactToDynamicsActionProperties` with a default value, read it in the builder or the action. |
| Add a result | Add a constant to `CrmSyncResults`, produce it in the action or client, add an option to `CrmSyncResultConditionProperties.Result`. |
| Connect a real Dynamics 365 | See [Going to production](#going-to-production). |

Keep these properties of the design when you change it:

- **Every exit path calls `Record`.** The condition reads what `Record` wrote; an exit that skips it looks like
  "no sync ran".
- **The builder stays pure.** It takes `CrmSyncSubject` and the properties and returns a record. Queries go
  in `CrmSyncSubjectGatherer`. This is what lets `DynamicsRecordBuilderTests` run without Xperience.
- **Process data holds outcomes, never personal data.** It is stored as JSON for the life of the process
  instance. Reasons are generic; exception details go to the event log.
- **Identifiers are permanent.** `SyncContactToDynamicsAction.IDENTIFIER`, `CrmSyncResultCondition.IDENTIFIER`
  and `CrmSyncResultData.Identifier` are stored with saved processes. Renaming one breaks every process that
  uses it.
- **The condition is read-only.** It evaluates what the action left behind and calls nothing external.

Run `dotnet test src/TrainingGuides.Admin.Tests` after a change. The tests cover the builder, the redactor,
contact value formatting and the contact field selector.

## Going to production

Replace the `ICrmClient` registration with a client that calls the Dataverse Web API. The client must:

- authenticate with credentials from user secrets or a key vault
- map the CRM's duplicate detection to `CrmSyncRequest.MatchKeys` and `DuplicateHandling`
- throw `CrmClientException` for failures a retry can fix (timeouts, throttling with HTTP 429, 5xx), so the
  process can branch on `Failed`
- respect a timeout budget, because automation steps run in a background queue

Check the official Kentico CRM integration packages first; they may already cover your case. The Dataverse
tables also need the custom `tg_*` columns listed in `DynamicsSchema`.

## Known limitations

- **Static data class provider.** `CrmSyncSubjectGatherer` calls `DataClassInfoProvider.GetDataClassInfo`,
  because Xperience 31.9.1 does not register `IInfoProvider<DataClassInfo>`. After updating to a version
  that does, inject it and call `GetAsync`.
- **Form data comes from the built-in trigger's data.** The source form and form answers are read from
  `FormSubmissionTriggerData`. A process started by another trigger sends the record without them.
- **Concurrent edits.** `Record` reloads the contact before saving to narrow the window in which it could
  overwrite another process's change to the same contact. It does not close it.
