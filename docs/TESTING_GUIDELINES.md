# Testing Guidelines

This is the living source of truth for FormPlatform test structure and practice. Apply it to new tests and when existing tests are changed. A structural refactor must preserve test scenarios and assertions unless a behavior change is intended.

## Test pyramid and responsibilities

Keep most tests fast and focused, with fewer tests exercising broader system boundaries:

1. **Unit tests** cover domain invariants and application use cases without external infrastructure. In the modular monolith, each module owns these tests for its Domain and Application behavior.
2. **Module integration tests** verify a module's adapters and wiring against real infrastructure, such as PostgreSQL, messaging, or an external service. Persistence and migration tests use PostgreSQL, the project's production provider.
3. **API/system integration tests** cover externally visible behavior through the API and composed modules, including routing, serialization, authentication, authorization, and important workflows.

Test behavior at the narrowest layer that proves the requirement. Keep domain rules in Domain tests, orchestration in Application tests, infrastructure behavior in integration tests, and composed API behavior in API integration tests.

## Module parity and project naming

Each module under `src/Modules/<Name>` maps to `tests/FormPlatform.Modules.<Name>.UnitTests`. Keep module unit test project, directory, and namespace names consistent. For example:

```text
tests/FormPlatform.Modules.Forms.UnitTests/
tests/FormPlatform.Modules.Identity.UnitTests/
tests/FormPlatform.Modules.Integration.UnitTests/
tests/FormPlatform.Modules.TenantManagement.UnitTests/
```

Use the exact project naming convention `FormPlatform.Modules.<Name>.UnitTests` and `FormPlatform.Modules.<Name>.IntegrationTests`, with matching project directories and namespaces. Create an `IntegrationTests` project for a module only when it has real infrastructure dependencies that need verification, such as a database repository, messaging adapter, or external service client. Do not create placeholder integration-test projects for modules without such dependencies. API/system tests belong in `tests/FormPlatform.Api.IntegrationTests/`. Pure reusable Building Blocks logic may use `tests/FormPlatform.BuildingBlocks.<Name>.UnitTests/`.

The solution entry, project filename, namespace, assembly name, `InternalsVisibleTo` declarations, and documented commands must all refer to the same project name. Remove obsolete project paths when renaming; do not keep duplicate legacy projects.

## Internal folder mirroring

Within each module unit test project, mirror the DDD layers with `Domain/` and `Application/` folders. Add `Common/` only when Test Builders, Object Mothers, or shared test data are actually needed; do not create empty or speculative folders:

```text
tests/FormPlatform.Modules.<Name>.UnitTests/
├── Domain/
│   ├── <AggregateOrEntity>Tests.cs
│   └── ValueObjects/
│       └── <ValueObject>Tests.cs
├── Application/
│   ├── Commands/
│   │   └── <Command>HandlerTests.cs
│   └── Queries/
│       └── <Query>HandlerTests.cs
└── Common/ (only when justified)
    └── Test Builders, Object Mothers, and shared test data
```

Create only folders that have relevant tests. Put reusable aggregate initialization in Test Builders or an Object Mother under `Common/`. Keep helpers small and explicit so that a reader can understand each scenario from its test method.

Integration test projects may use layer folders such as `Infrastructure/` to show which adapter boundary they exercise. A test that reaches a real database, external API, or disk is an integration test and must not be classified as a unit test, even if the setup is optional or environment-gated.

## Naming and test structure

Name test classes after the production type or behavior with a `Tests` suffix. Name test methods using:

```text
[MethodOrFeature]_[Scenario]_[ExpectedResult]
```

For example: `Publish_WhenSchemaIsInvalid_ReturnsValidationError`.

Use the Arrange-Act-Assert (AAA) pattern in every test method. Make setup, the single action under test, and outcome assertions easy to distinguish. Each test should focus on one behavior and have a clear reason to fail. Use a theory for a small, coherent set of inputs that share the same expected behavior.

## Core design rules

These rules apply the principles described in *Unit Testing: Principles, Practices, and Patterns* by Vladimir Khorikov, *xUnit Test Patterns* by Gerard Meszaros, and *Working Effectively with Legacy Code* by Michael Feathers:

- Test observable behavior through public contracts. Never test private methods or couple tests to private state and incidental implementation details.
- Never mock Entities, Value Objects, or Domain Aggregates. Construct real domain objects and test their behavior directly.
- Do not put production business logic or production control flow (`if`, `for`, or `try-catch`) inside test methods. Tests arrange input, invoke the system under test, and assert outcomes; they must not reproduce the algorithm being tested.
- Use test doubles only at external boundaries. A stub supplies input, a fake provides a lightweight working implementation, and a mock verifies an interaction when that interaction is part of the required behavior. Prefer a real implementation or simple fake when practical.
- Do not mock the persistence adapter while testing its persistence behavior. Use the real PostgreSQL provider for database and migration tests.
- Keep tests deterministic, isolated, and repeatable. Control time and randomness through explicit seams when needed; avoid dependence on test order or unrelated environment state.
- When changing legacy code, first characterize the existing externally visible behavior, then introduce narrow seams and refactor in small steps while keeping those tests passing.
- Avoid elaborate fixture hierarchies and shared helpers that conceal important scenario setup. Put justified reusable builders in `Common/`.

## Definition of Done and PR checklist

For a feature, add tests for the changed domain invariants, important application success and failure paths, and any changed persistence, messaging, adapter, or API boundary. Choose only the layers relevant to that feature, but cover each changed boundary at the appropriate level. Preserve existing scenarios during test-only refactors.

Before merging, confirm that:

- Tests follow module parity, DDD folder placement, and the naming convention above.
- Unit tests use real domain objects and contain no production control flow or copied business algorithms.
- Integration tests are classified and configured for the real external boundary they exercise.
- Solution and project references contain no stale or duplicate project entries.
- `dotnet test` passes cleanly with no warnings.
