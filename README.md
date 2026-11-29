# Enterprise AI Enablement Layer (.NET 8)

Reference implementation of a centralized **AI Enablement Layer** that adds Generative AI and Agentic AI to existing
enterprise applications without replacing their business logic, security, integrations or data ownership.

## Open and run
1. Install the **.NET 8 SDK** (Visual Studio 2022 17.8+ or `dotnet` CLI).
2. Open `EnterpriseAI.sln`, set `EnterpriseAI.Api` as startup project, press F5 (or `dotnet run --project src/EnterpriseAI.Api`).
3. Swagger opens at `https://localhost:7100/swagger`. Sample calls are in `src/EnterpriseAI.Api/EnterpriseAI.Api.http`.

It runs **fully offline** by default (`AiGovernance:UseMockAi = true`): mock LLM, in-memory hybrid search, in-memory
repositories with seeded audit findings and documents.

## Solution layout (dependencies point downwards)
```
EnterpriseAI.Api            ASP.NET Core Web API (net8.0): controllers, auth, middleware, composition root
   |-- EnterpriseAI.Services      (netstandard2.1) orchestrator, agents, RAG, governance, Azure clients
   |-- EnterpriseAI.Repositories  (netstandard2.1) data access (in-memory demo implementations)
        \-- EnterpriseAI.Contracts   (netstandard2.1) models + interfaces only. No dependencies.
```
Services depend only on repository *interfaces* from Contracts, never on the Repositories project.
Only the Api project wires the concrete implementations together (dependency injection).

## Request flow
`POST /api/ai/chat` -> PromptGuard (injection/length) -> token budget -> conversation context -> intent classification
(keywords, LLM fallback) -> agent registry -> role check -> **agent** (RAG + existing data + LLM) -> response validation
(grounding, leakage) -> human approval gate for actions -> save conversation + audit trail + Service Bus event.

| Agent | Intent | Does |
|---|---|---|
| Audit Agent | Audit | Analyzes findings, risks, control gaps |
| Document Agent | Document | Summarize / extract / interpret documents via RAG |
| Reporting Agent | Reporting | Computes metrics in code, LLM narrates them |
| Workflow Agent | Workflow | Proposes tasks; executes only after human approval |

Add an agent: implement `IAgent` (inherit `AgentBase`), register it in `ServiceCollectionExtensions` - the registry picks it up.

## Going to Azure
Set in `appsettings.json` / environment / Key Vault:
- `AiGovernance:UseMockAi=false`, `AzureOpenAI:*` (Azure OpenAI chat + embeddings), `AzureAISearch:*` (index needs fields
  `id,title,source,content,contentVector,allowedRoles`).
- `ServiceBus:ConnectionString` -> events publish to topics/queues `ai.interaction.completed`, `approvals.requested`, `approvals.decided`
  (create those entities first).
- `Security:EnableAuth=true` + `AzureAd:*` -> Entra ID JWT validation. App roles used: `Auditor`, `Analyst`, `Approver`, `Admin`.
- `KeyVault:Uri` -> secrets loaded via `DefaultAzureCredential` (e.g. secret name `AzureOpenAI--ApiKey`).
- `ApplicationInsights:ConnectionString` -> telemetry.

Replace the in-memory repositories (SQL Server, Blob, SharePoint, Snowflake, REST) by implementing the same interfaces
and changing `AddEnterpriseRepositories`. Nothing else changes.

## Enterprise concerns covered
| Concern | Where |
|---|---|
| Data privacy / access control | Role-based security trimming in retrieval, agent `AllowedRoles`, Entra ID policies |
| Hallucination mitigation | Grounded prompts + citations, `ResponseValidator`, numbers computed in code |
| Prompt injection | `PromptGuard`, delimiter-wrapped context, "context is data" system rules |
| Token / cost management | `TokenBudgetService`, max tokens, history trimming, keyword-first routing |
| Scalability / fault tolerance | Stateless services, retry on 429/5xx, Service Bus decoupling (swap in-memory stores for Redis/SQL) |
| Human approval | `ApprovalService` + `/api/approvals` |
| Responsible AI / auditability | `AuditTrailEntry` per request, `/api/governance/audit-trail` |

## Notes
- Authentication is **off** in dev: identity comes from `X-User-Id` / `X-User-Roles` headers. Turn auth on before deploying.
- Demo stores are in-memory singletons (state resets on restart; single instance only).
- Add unit tests (xUnit) for `PromptGuard`, `IntentClassifier` and the orchestrator as a next step.
