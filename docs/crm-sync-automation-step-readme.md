# CRM sync after a form submission

When a visitor submits the *Content preference* form, the built-in **Form** trigger can start an automation process for that contact. In Automation Builder, a marketer adds **Sync to Dynamics 365** to prepare a lead or contact for sales. A separate condition, **CRM sync result is**, lets the marketer choose what happens next.

You can run the sample without a Dynamics account. The action reads Xperience data and records the outcome in Xperience, but its `ICrmClient` implementation simulates the CRM write. To connect a live CRM, you replace the client rather than rewriting the automation process.

- Code: `src/TrainingGuides.Admin/Automation/CrmSync/`
- Xperience version: 32.0.1
- Demo process (CI repository): *Custom step: Sync to CRM*, disabled by default
- Tests: `src/TrainingGuides.Admin.Tests/Automation/CrmSync/`

## How the action works

Marketers see one sync step. Its properties describe what they want to send: a lead or a contact, which details to include, and what to do with a duplicate. At runtime, `SyncContactToDynamicsAction.Execute` applies those choices to the contact and the submission that triggered this particular run.

| Phase | Class | What it does |
|---|---|---|
| Guard | `SyncContactToDynamicsAction` | Checks whether sync is enabled, the contact has an email address, and any required marketing consent is present. If a check fails, the action goes straight to Record with `Skipped`; it never calls the client. |
| Gather | `CrmSyncSubjectGatherer` | Uses the trigger's form and submission IDs to find the original inquiry, even if the visitor has submitted another form since. It gathers the contact values, form answers, and activity summary the step needs. |
| Build | `DynamicsRecordBuilder` | Maps those values and the marketer's settings to a `DynamicsRecord`. To change which Dynamics attribute receives a value, start here. The builder doesn't query Xperience or call the CRM. |
| Send | `ICrmClient` | Receives the record, match keys, and duplicate policy. `SimulatedDynamicsCrmClient` simulates creating, updating, or leaving a matching record alone. The action turns an expected `CrmClientException` into `Failed`; unexpected exceptions propagate. |
| Record | `SyncContactToDynamicsAction.Record` | Saves the outcome for the next step, including deliberate skips. It also updates the available sync fields on the contact and optionally logs a timeline activity. |

Before sending, the action logs the payload through `DynamicsPayloadRedactor`, which keeps attribute
names, option set codes and value lengths, and replaces personal values with a marker.

## How the process decides whether to retry

The action does the work; the condition reads what happened. **The sync** selects the outcome to test. `Created` and `Updated` both count as reaching Dynamics. `Skipped` means the step deliberately made no write, for example because required consent was missing. `Failed` means the CRM call failed. A false answer to “Did the sync reach Dynamics?” does **not** by itself justify a retry.

**Judge by** selects which attempt the condition checks:

- **The last sync step in this process** (default) checks this process instance. If no sync step has run here, the condition returns false without falling back to contact history. Use this source and test for `Failed` to retry a failed call without retrying a deliberate skip.
- **The contact's record right now** checks the latest sync status stored on the contact, which another process may have written. It does not query Dynamics.

> For example, yesterday's inquiry may have created a lead and today's attempt may have failed. The contact still has yesterday's CRM record ID. That ID identifies the lead; it doesn't tell you whether today's update succeeded.

### Where to inspect an outcome

| Store | Content | Scope |
|---|---|---|
| Process data, `CrmSyncResultData` | Result, record ID, record type, attempt time (UTC), reason | This process instance; the latest sync step overwrites earlier ones |
| Contact field `TrainingGuidesContactCrmSyncStatus` | Result, on every attempt | The contact, across all processes |
| Contact fields `TrainingGuidesContactCrmRecordId`, `TrainingGuidesContactCrmSyncedOn` | Record ID, time (server local) | Written on success only, so a failed attempt keeps the pointer to the existing CRM record |
| Activity `CRMSync` | Timeline entry describing the outcome | When activity logging is on and the contact has a previous activity with a channel |
| Event log | Redacted payload before a send; diagnostic details for CRM errors | Use for troubleshooting, not for branching |

## Run the sample

1. Restore the Continuous Integration repository for `TrainingGuides.Web`. In **Automation**, enable *Custom step: Sync to CRM*.
2. On the live site, submit the *Content preference* form with an email address and agree to `TrainingGuides.CrmConsent`.
3. Check the contact's CRM status for the outcome. If the step logged an activity, you'll also see a **CRM sync** activity (`CRMSync`) on the contact's timeline. To inspect what the client received, look for the redacted payload in the event log.
4. To exercise the retry branch, set `Simulation:FailureRatePercent` to `100` in the [environment settings](#environment-settings), restart the application, and submit again. Both the initial call and its retry will fail at this setting. Restore the previous value and restart after the test.

## What to bring into another project

Registering the action makes it available in Automation Builder. It doesn't create the contact fields, activity type, or form that the sample uses. When adapting the step, check the following alongside the C# code:

| Object | Where | Details |
|---|---|---|
| Contact fields | *Contact management* → Contact class | `TrainingGuidesContactCrmSyncStatus` (text, 20), `TrainingGuidesContactCrmRecordId` (text, 100), `TrainingGuidesContactCrmSyncedOn` (date and time). Field names are constants in `CrmSyncResults`. Show them in the read-only contact UI forms only; the step owns their values. |
| Activity type | *Contact management* → Activity types | Code name `CRMSync` (`CrmSyncActivityLogger.ACTIVITY_TYPE`), enabled |
| Consent | *Data protection* → Consents | `TrainingGuides.CrmConsent`. `CrmConsentInstaller` creates it on startup when it is missing. |
| Consent field | The form that starts the process | A consent agreement field for `TrainingGuides.CrmConsent` |
| Optional contact field | Contact class | `TrainingGuidesContactInterest` (text, 200, caption *Contact interest*), used by the demo process to show *Include contact fields* |
| Configuration | `appsettings.json` | Section `TrainingGuides:CrmSyncAutomation` (below) |
| Services | `ServiceCollectionExtensions.cs` in `TrainingGuides.Admin` | The `CrmSync` block, plus `TimeProvider.System` |

Give every custom contact field a caption: the *Include contact fields* selector and the CRM record show
the caption, and fall back to the column name without one.

### Environment settings

Step properties apply to one action on the marketer's canvas. Environment settings apply to every sync action in the application. Set them under `TrainingGuides:CrmSyncAutomation` in `src/TrainingGuides.Web/appsettings.json`. At startup, `CrmSyncAutomationOptionsValidator` checks the consent code name and simulation settings and reports invalid values by key.

*| Key | Purpose |
|---|---|
| `Enabled` | `false` makes every sync step end with `Skipped`. Use it to switch the integration off per environment. |
| `OrganizationUrl` | Dynamics organization. The simulator includes it in create and update logs but does not connect to it. Intended for a real client. |
| `MarketingConsentCodeName` | Consent the step checks. Required. |
| `OwningTeams` | Options of the step's *Assign to* drop-down. |
| `Simulation:LatencyMs` | Simulated response time. |
| `Simulation:ExistingRecordRatePercent` | Share of contacts the simulator treats as already in the CRM (0–100). |
| `Simulation:FailureRatePercent` | Share of calls that fail (0–100). Set to 100 to exercise the retry branch. |
*
The section holds no credentials. A real client reads them from user secrets or a key vault.

## Where to make a change

| Goal | Change |
|---|---|
| Send another contact value | Pick it in the step's *Include contact fields*: no code. It arrives in `tg_contactdetails` as a `Label: value` line. |
| Map a value to its own Dynamics attribute | Add the attribute to `DynamicsSchema`, set it in `DynamicsRecordBuilder.Build`, add it to the redactor's personal attributes when it identifies a person, and exclude the source field in `ContactFieldCatalog`. |
| Change a lead source or rating option | Update its entry in `CrmOptionSets`: saved value, label and CRM integer. The sample uses Dynamics codes; adapt them for the target CRM. Keep existing saved values stable for configured processes. |
| Add a step setting | Add a property to `SyncContactToDynamicsActionProperties` with a default value, read it in the builder or the action. |
| Add a result | Add a constant to `CrmSyncResults`, produce it in the action or client, add an option to `CrmSyncResultConditionProperties.Result`. |
| Connect a live CRM | Replace the simulated client; see [Connect a live CRM](#connect-a-live-crm). |

Keep these properties of the design when you change it:

- **Record each expected outcome, including a skip.** Otherwise the condition has no result for this attempt and may read an earlier result if another sync step already ran in this process.
- **The builder stays pure.** It takes `CrmSyncSubject` and the properties and returns a record. Queries go
  in `CrmSyncSubjectGatherer`. This is what lets `DynamicsRecordBuilderTests` run without Xperience.
- **Keep saved option values stable.** Lead source and rating providers and the record builder use the same
  `CrmOptionSets` catalog. Changing or removing a saved value can break existing processes; an unknown
  value stops the step before sending.
- **Process data holds outcomes, never personal data.** It is stored as JSON for the life of the process
  instance. Reasons are generic; exception details go to the event log.
- **Identifiers are permanent.** `SyncContactToDynamicsAction.IDENTIFIER`, `CrmSyncResultCondition.IDENTIFIER`
  and `CrmSyncResultData.Identifier` are stored with saved processes. Renaming one breaks every process that
  uses it.
- **The condition is read-only.** It evaluates what the action left behind and calls nothing external.

Run `dotnet test src/TrainingGuides.Admin.Tests` after a change. The tests cover the builder, the redactor,
contact value formatting and the contact field selector.

## Connect a live CRM

Implement `ICrmClient` and register your implementation in place of `SimulatedDynamicsCrmClient`. For Dynamics 365, the client can call the Dataverse Web API. For another CRM, translate the sample's record fields and match keys to the target system. Keep the same outcome values so the marketer's condition still works. Your client must:

- authenticate with credentials from user secrets or a key vault
- map the CRM's duplicate detection to `CrmSyncRequest.MatchKeys` and `DuplicateHandling`
- throw `CrmClientException` for failures a retry can fix (timeouts, throttling with HTTP 429, 5xx), so the
  process can branch on `Failed`
- respect a timeout budget, because automation steps run in a background queue

If a request times out, the remote system may already have written the record. When retrying is appropriate, match and update the existing record rather than unconditionally creating another.

Check the official Kentico CRM integration packages first; they may already cover your case. The Dataverse
tables also need the custom `tg_*` columns listed in `DynamicsSchema`.

## Known limitations

- **Static data class provider.** `CrmSyncSubjectGatherer` calls `DataClassInfoProvider.GetDataClassInfo`.
  The sample was written against Xperience 31.9.1, which did not register `IInfoProvider<DataClassInfo>`.
  Current versions do (see *Injectable provider for data classes* in the
  [changelog](https://docs.kentico.com/changelog)), so this call can be replaced by injecting
  `IInfoProvider<DataClassInfo>` and calling `GetAsync(form.FormClassID, cancellationToken)`.
- **Form data comes from the built-in trigger's data.** The source form and form answers are read from
  `FormSubmissionTriggerData`. A process started by another trigger sends the record without them.
- **Concurrent edits.** `Record` reloads the contact before saving to narrow the window in which it could
  overwrite another process's change to the same contact. It does not close it.
