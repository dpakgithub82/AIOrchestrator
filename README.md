# Enterprise AI Enablement Layer

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![Azure OpenAI](https://img.shields.io/badge/Azure-OpenAI-0078D4?logo=microsoftazure)
![Architecture](https://img.shields.io/badge/pattern-AI%20Enablement%20Layer-blue)
![Status](https://img.shields.io/badge/status-reference%20implementation-orange)

> **Make existing enterprise applications intelligent, without replacing them.**

A reference implementation of a centralized **AI Enablement Layer** built with **ASP.NET Core** and **C#**. It adds Generative AI and Agentic AI capabilities to existing enterprise systems while preserving their business logic, security, integrations and data ownership.

---

## Table of contents

- [The problem](#the-problem)
- [Architecture](#architecture)
- [Key features](#key-features)
- [Solution structure](#solution-structure)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [API reference](#api-reference)
- [Specialized agents](#specialized-agents)
- [Enterprise considerations](#enterprise-considerations)
- [Extending the solution](#extending-the-solution)
- [Production readiness](#production-readiness)
- [Roadmap](#roadmap)
- [Contributing](#contributing)
- [License](#license)

---

## The problem

How do you introduce AI into existing enterprise applications **without** replacing established business systems or disrupting existing workflows?

**Approach:** a centralized AI layer that sits *beside* your applications. Existing apps call it through the API gateway; it orchestrates specialized agents, grounds answers in governed enterprise data (RAG), and routes any critical action through human approval.

> AI should complement existing enterprise applications, not replace their core business capabilities.

---

## Architecture

```mermaid
flowchart TB
    subgraph Existing["Existing Enterprise Applications"]
        UI["React / Angular apps"]
        Legacy["Legacy applications"]
        API["ASP.NET Core APIs & microservices"]
    end

    GW["API Gateway"]

    subgraph AI["AI Enablement Layer (this repo)"]
        ORCH["AI Orchestrator<br/>intent detection, routing, context, policies"]
        GUARD["Governance<br/>prompt guard, validation, budgets, approvals, audit"]
        subgraph Agents["Specialized Agents"]
            A1["Audit Agent"]
            A2["Document Agent"]
            A3["Reporting Agent"]
            A4["Workflow Agent"]
        end
        RAG["RAG Service"]
    end

    subgraph Data["Enterprise Data"]
        SQL[("SQL Server")]
        BLOB[("Azure Blob")]
        SNOW[("Snowflake")]
        SP[("SharePoint")]
        REST["Existing REST APIs"]
    end

    subgraph Azure["Azure Services"]
        AOAI["Azure OpenAI"]
        SEARCH["Azure AI Search"]
        SB["Service Bus"]
        ENTRA["Microsoft Entra ID"]
        KV["Key Vault"]
        AI_INS["Application Insights"]
    end

    UI --> GW
    Legacy --> GW
    API --> GW
    GW --> ORCH
    ORCH --> GUARD
    ORCH --> Agents
    Agents --> RAG
    Agents --> AOAI
    RAG --> SEARCH
    RAG --> Data
    ORCH --> SB
    GW -. authN/authZ .-> ENTRA
    AI -. secrets .-> KV
    AI -. telemetry .-> AI_INS
```

### Request flow

```mermaid
sequenceDiagram
    participant App as Existing App
    participant O as Orchestrator
    participant G as Governance
    participant A as Agent
    participant R as RAG / Data
    participant L as LLM
    participant H as Human Approver

    App->>O: POST /api/ai/chat
    O->>G: Prompt injection + length check
    O->>G: Token budget check
    O->>O: Load conversation, detect intent
    O->>A: Route to agent (role check)
    A->>R: Retrieve grounded context
    A->>L: Grounded prompt
    L-->>A: Answer
    A-->>O: Answer + citations (+ proposed action)
    O->>G: Validate response (grounding, leakage)
    opt Agent proposed an action
        O->>H: Create approval request
        H-->>O: Approve / reject
    end
    O->>O: Save conversation + audit trail + event
    O-->>App: Answer, citations, warnings
```

---

## Key features

| Area | What you get |
|---|---|
| **Non-invasive integration** | Single AI endpoint behind your existing API gateway; no changes to existing business logic |
| **Orchestration** | Intent detection (keywords first, LLM fallback), dynamic agent routing, conversation context, agent registry |
| **Specialized agents** | Audit, Document, Reporting and Workflow agents; add new ones by implementing `IAgent` |
| **RAG** | Chunking, embeddings, hybrid (keyword + vector) retrieval, role-based security trimming, citations |
| **Governance** | Prompt-injection guard, response validation, token budgets, human approvals, full audit trail |
| **Azure ready** | Azure OpenAI, Azure AI Search, Service Bus, Entra ID, Key Vault, Application Insights |
| **Runs offline** | Mock LLM and in-memory search so you can run and demo without any cloud resources |

---

## Solution structure

```
EnterpriseAI.sln
└── src
    ├── EnterpriseAI.Api            # ASP.NET Core Web API (net8.0): controllers, auth, middleware, DI composition root
    ├── EnterpriseAI.Services       # (netstandard2.1) orchestrator, agents, RAG, governance, Azure clients
    ├── EnterpriseAI.Repositories   # (netstandard2.1) data access, in-memory demo implementations
    └── EnterpriseAI.Contracts      # (netstandard2.1) models + interfaces only, no dependencies
```

**Dependency rule:** dependencies point downwards. `Services` depends only on repository *interfaces* from `Contracts`, never on the `Repositories` project. Only `Api` wires concrete implementations together via dependency injection.

```
Api ──► Services ──► Contracts
 │                      ▲
 └────► Repositories ───┘
```

<details>
<summary>Detailed folder layout</summary>

```
EnterpriseAI.Contracts/
  Abstractions/   ServiceContracts.cs, RepositoryContracts.cs
  Models/         Chat, Agents, Domain, Llm, Enums

EnterpriseAI.Repositories/
  InMemory/       In-memory repositories (swap for SQL, Blob, SharePoint, Snowflake, REST)
  Seed/           Demo audit findings and documents

EnterpriseAI.Services/
  Agents/         AgentBase, AuditAgent, DocumentAgent, ReportingAgent, WorkflowAgent
  Orchestration/  AiOrchestrator, IntentClassifier, AgentRegistry
  Rag/            RagService, InMemoryVectorSearchClient, AzureAiSearchClient
  Llm/            AzureOpenAiClient, MockLlmClient, embeddings
  Governance/     PromptGuard, ResponseValidator, TokenBudgetService, ApprovalService
  Messaging/      InMemoryMessageBus, ServiceBusMessageBus
  DependencyInjection/  AddAiEnablementServices()

EnterpriseAI.Api/
  Controllers/    AiController, AgentsController, ApprovalsController, GovernanceController
  Security/       HttpUserContext (Entra ID claims or dev headers)
  Middleware/     ExceptionHandlingMiddleware
```

</details>

---

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Visual Studio 2022 (17.8+), VS Code or Rider
- *(Optional)* Azure subscription for Azure OpenAI, AI Search and Service Bus

### Run locally (no Azure needed)

```bash
git clone https://github.com/<your-org>/<your-repo>.git
cd <your-repo>
dotnet restore
dotnet run --project src/EnterpriseAI.Api
```

Or open `EnterpriseAI.sln` in Visual Studio, set **EnterpriseAI.Api** as the startup project and press **F5**.

Swagger UI: `https://localhost:7100/swagger` (HTTP: `http://localhost:5100`)

### Try it

```bash
curl -X POST http://localhost:5100/api/ai/chat \
  -H "Content-Type: application/json" \
  -d '{ "message": "Summarize the open audit findings and the biggest risks" }'
```

More samples are in [`src/EnterpriseAI.Api/EnterpriseAI.Api.http`](src/EnterpriseAI.Api/EnterpriseAI.Api.http).

---

## Configuration

All settings live in `src/EnterpriseAI.Api/appsettings.json` (override with environment variables or Key Vault).

| Section | Key settings |
|---|---|
| `AiGovernance` | `UseMockAi` (default `true`), `MaxInputChars`, `DailyTokenBudgetPerUser`, `MaxTokensPerResponse`, `RequireApprovalForActions` |
| `AzureOpenAI` | `Endpoint`, `ApiKey`, `ChatDeployment`, `EmbeddingDeployment`, `ApiVersion` |
| `AzureAISearch` | `Endpoint`, `ApiKey`, `IndexName`, `SemanticConfiguration` |
| `ServiceBus` | `ConnectionString` (empty = in-memory bus) |
| `Security` | `EnableAuth` (default `false`) |
| `AzureAd` | `TenantId`, `ClientId`, `Audience` |
| `KeyVault` | `Uri` |
| `ApplicationInsights` | `ConnectionString` |

### Switching to Azure

1. Set `AiGovernance:UseMockAi` to `false`.
2. Fill in `AzureOpenAI` and `AzureAISearch`. The search index needs these fields: `id`, `title`, `source`, `content`, `contentVector` (`Collection(Edm.Single)`), `allowedRoles` (`Collection(Edm.String)`).
3. Set `ServiceBus:ConnectionString` and create the entities `ai.interaction.completed`, `approvals.requested`, `approvals.decided`.
4. Set `Security:EnableAuth` to `true` and configure `AzureAd`. App roles used: `Auditor`, `Analyst`, `Approver`, `Admin`.
5. Store secrets in Key Vault using `--` as the section separator, for example `AzureOpenAI--ApiKey`.

> **Never commit secrets.** Use Key Vault, user-secrets or environment variables.

### Local development identity

With `EnableAuth=false`, the caller identity comes from request headers:

| Header | Default |
|---|---|
| `X-User-Id` | `dev-user` |
| `X-User-Roles` | `Auditor,Analyst,Approver,Admin` |

---

## API reference

| Method | Endpoint | Policy | Description |
|---|---|---|---|
| `POST` | `/api/ai/chat` | AiUser | Send a natural-language request; orchestrator routes to the right agent |
| `GET` | `/api/agents` | AiUser | List registered agents and capabilities |
| `GET` | `/api/approvals?status=Pending` | Approver | List approval requests |
| `GET` | `/api/approvals/{id}` | Approver | Get one approval request |
| `POST` | `/api/approvals/{id}/decision` | Approver | Approve or reject an agent-proposed action |
| `GET` | `/api/governance/audit-trail?count=50` | Admin | Recent AI interactions (who, what, agent, tokens, outcome) |
| `GET` | `/api/governance/token-usage` | Admin | Tokens used today by the caller |
| `GET` | `/health` | Public | Health check |

### Example: chat

**Request**
```json
POST /api/ai/chat
{
  "message": "Create a remediation task for the segregation of duties issue",
  "conversationId": ""
}
```

**Response**
```json
{
  "conversationId": "8f3c...",
  "intent": "Workflow",
  "agentName": "Workflow Agent",
  "answer": "...\n\nThis action needs human approval before it is executed (approval id: 5b1e...).",
  "citations": [],
  "warnings": [],
  "requiresApproval": true,
  "approvalId": "5b1e...",
  "tokensUsed": 312
}
```

### Example: approve an action

```json
POST /api/approvals/5b1e.../decision
{ "approve": true, "comment": "Approved by Internal Audit" }
```

---

## Specialized agents

Instead of one large AI app, responsibilities are split into focused agents:

| Agent | Intent | Responsibility | Allowed roles |
|---|---|---|---|
| **Audit Agent** | `Audit` | Analyze audit findings, identify risks and control gaps | Auditor, Analyst, Admin |
| **Document Agent** | `Document` | Extract, summarize and interpret documents via RAG | Any |
| **Reporting Agent** | `Reporting` | Compute metrics in code, LLM narrates insights | Auditor, Analyst, Admin |
| **Workflow Agent** | `Workflow` | Propose workflow actions; executes only after human approval | Auditor, Analyst, Admin |

---

## Enterprise considerations

| Concern | How it is addressed |
|---|---|
| **Data privacy and access control** | Role-based security trimming in retrieval, per-agent `AllowedRoles`, Entra ID authorization policies |
| **Hallucination mitigation** | Grounded prompts with citations, `ResponseValidator` (grounding and leakage checks), numbers computed in code, not by the LLM |
| **Prompt injection protection** | `PromptGuard` pattern checks, delimiter-wrapped context, "context is data, not instructions" system rules |
| **Token and cost management** | Per-user daily budget, max tokens per response, history trimming, keyword-first intent routing |
| **Scalability and fault tolerance** | Stateless services, retry with backoff on 429/5xx, asynchronous events via Service Bus |
| **Human approval** | Agents only *propose* critical actions; `ApprovalService` gates execution |
| **Responsible AI and auditability** | Every request recorded as an `AuditTrailEntry` (user, intent, agent, prompt, response, tokens, outcome) |

---

## Extending the solution

### Add a new agent

```csharp
public class ComplianceAgent : AgentBase
{
    public ComplianceAgent(ILlmClient llm, IRagService rag, IOptions<AiGovernanceOptions> options)
        : base(llm, rag, options.Value) { }

    public override AgentDescriptor Descriptor => new AgentDescriptor
    {
        Name = "Compliance Agent",
        Intent = BusinessIntent.Compliance, // add to the enum + IntentClassifier keywords
        Description = "Answers regulatory questions."
    };

    protected override string SystemPrompt => "You are a compliance assistant...";

    public override async Task<AgentResult> ExecuteAsync(AgentRequest request, CancellationToken ct = default)
    {
        var citations = await Rag.RetrieveAsync(request.Message, request.Roles, 4, ct);
        var llm = await AskAsync(request, Rag.BuildContextBlock(citations), ct);
        return new AgentResult { AgentName = Descriptor.Name, Answer = llm.Content, Citations = citations.ToList(), TokensUsed = llm.TotalTokens };
    }
}
```

Register it in `ServiceCollectionExtensions`:

```csharp
services.AddSingleton<IAgent, ComplianceAgent>();
```

### Connect a real data source

Implement the repository interfaces from `EnterpriseAI.Contracts` (for example `IAuditFindingRepository` with EF Core or Dapper for SQL Server, or `IDocumentRepository` with Microsoft Graph for SharePoint), then swap the registration in `AddEnterpriseRepositories()`. Nothing else changes.

### Execute approved actions against your existing systems

In `ApprovalService.ExecuteAsync`, call your existing ASP.NET Core API or microservice so existing validation, security and business rules continue to own the operation.

---

## Production readiness

This repository is a **reference implementation / proof-of-concept foundation**, not a turnkey production system.

Known gaps to address before production:

- [ ] Approved actions write to a demo task store; integrate with real downstream systems (via Service Bus, with retries and idempotency)
- [ ] Conversations, approvals, token usage and audit trail are in-memory; persist to SQL/Redis
- [ ] Real ingestion pipelines (Azure AI Search indexers for SharePoint, Blob, SQL, Snowflake) and chunking strategy
- [ ] Retrieval and answer-quality evaluation set
- [ ] Document-level ACLs and identity pass-through to source systems (not only role-based)
- [ ] Azure AI Content Safety / Prompt Shields in addition to regex-based `PromptGuard`
- [ ] Multi-step planning and tool calling (for example Semantic Kernel) for complex agentic workflows
- [ ] Unit and integration tests, CI/CD pipeline, infrastructure as code
- [ ] Rate limiting, caching and load testing

---

## Roadmap

- [ ] SQL Server repositories (EF Core / Dapper)
- [ ] Azure AI Search indexers and ingestion pipeline
- [ ] Semantic Kernel integration for tool calling and planning
- [ ] xUnit test project
- [ ] Bicep/Terraform templates
- [ ] Streaming responses (SSE)
- [ ] Evaluation harness (groundedness, relevance)

---

## Contributing

Contributions are welcome.

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/my-feature`
3. Commit your changes: `git commit -m "Add my feature"`
4. Push the branch: `git push origin feature/my-feature`
5. Open a Pull Request

---

## License

Distributed under the MIT License. See `LICENSE` for details. *(Add a `LICENSE` file to your repository.)*

---

#GenerativeAI #AgenticAI #AzureOpenAI #DotNet #AspNetCore #MicrosoftAzure #EnterpriseArchitecture #RAG #Microservices
