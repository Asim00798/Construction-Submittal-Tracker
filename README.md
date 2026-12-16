# Construction Submittal Tracker

A web application for managing the technical submittal process in construction projects, from submission through review, revision, and approval.

Built as a domain-centric modular monolith on .NET 8 and deployed single-tenant for a general contractor's internal staff. External parties (subcontractors, suppliers, architects, engineers, owners) are recorded as data and interact with the system through the internal team.

## Contents

- [Getting Started](#getting-started)
- [Documentation](#documentation)
- [Tech Stack](#tech-stack)
- [Project Structure](#project-structure)
- [Status](#status)
- [License](#license)

---

## Getting Started

See **[setup-guide.md](./setup-guide.md)** for prerequisites, database setup, migrations, seeded accounts, and first-run instructions.

---

## Documentation

The full specification lives in [`docs/`](./docs/). Start with the document that matches what you need:

| Topic | Document |
|---|---|
| Business context, problem, stakeholders | [Business Understanding](./docs/buisness-understanding/submittal-tracker-business-model.md) |
| What the system must do | [Technical Requirements](./docs/technical-requirements/Technical_Requirements_Document.md) |
| Business concepts and rules | [Domain Model](./docs/domain-model/Construction_Submittal_Tracker_Domain_Model.md) |
| Database schema | [Data Model](./docs/data-model/Construction_Submittal_Tracker_Data_Model.md) |
| System structure and layers | [Architecture Design](./docs/architecture-design/construction_submittal_tracker_architecture_design.md) |
| Design by layer and capability | [Technical Design](./docs/technical-design/README.md) |
| User workflows and use cases | [Business Workflows](./docs/business-workflows/submittal_tracker_business_scenarios.md) |
| Architectural decisions (ADRs) | [Decisions](./docs/decistions/README.md) |

---

## Tech Stack

- **Runtime:** .NET 8 LTS, C# 12
- **Web:** ASP.NET Core MVC, Razor Views, Bootstrap 5
- **Data:** Microsoft SQL Server 2019+, EF Core 8
- **Auth:** ASP.NET Core Identity (cookie-based)
- **Tests:** xUnit

---

## Project Structure

```text
SubmittalTracker.sln
├── SubmittalTracker.Domain/            Business model, framework-free
├── SubmittalTracker.Application/       Orchestration, contracts, DTOs
├── SubmittalTracker.Infrastructure/    DbContext, EF configs, Identity, repositories, file storage
├── SubmittalTracker.Web/               Controllers, views, view models, composition root
├── SubmittalTracker.Tests/             (Unit, Integration) tests, Xunit framework
└── docs/                               Full specification set
```

Each layer is organized into six business modules (Submittals, Projects, Users, SpecSections, Companies, Dashboard) plus a shared `Common` namespace. Module boundaries, layer rules, and dependency direction are documented in the [Module Design](./docs/technical-design/cross-cutting/module_design.md) and [Architecture Design](./docs/architecture-design/construction_submittal_tracker_architecture_design.md).

---

## Status

| Layer | Status |
|---|---|
| Domain | Complete |
| Application | Complete |
| Infrastructure | Complete |
| Web | Complete |
| Test suite | Complete |

---

## License

MIT.
