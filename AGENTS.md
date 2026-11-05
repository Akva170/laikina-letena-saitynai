# Laikina letena

## Scope and sources

- This repository is the SAITYNAI module project. Use its module criteria, not the previous PVP report requirements.
- Start with README.md, docs/lab0/project-description.md, docs/verification/lab0.md and docs/architecture/environment.md. The project description is proposed functionality, not implementation evidence.
- Work only on the currently authorized stage. The initial snapshot contains completed local LAB 1; do not start LAB 2 without instruction.
- Preserve existing files and user changes. Inspect nested AGENTS.md, the active branch, status and diffs before edits.

## Language and design

- Code, identifiers, filenames and API names are English; UI and project explanations are Lithuanian.
- Preserve Shelter -> Animal -> FosterApplication (1:N -> 1:N). User is a separate identity entity.
- Use one ASP.NET Core backend project: controllers handle HTTP, services business rules, EF Core data access. Use DTOs; do not expose database entities directly.
- Keep React pages, reusable components and API calls separate. Avoid unnecessary dependencies or architecture layers.
- Validate input, ownership, role permissions and parent-child relationships on the server. Use consistent errors and meaningful HTTP status codes.
- Preserve approved status transitions and deletion restrictions in the LAB 0 description. Do not silently expand features.
- Future formatting: .editorconfig for C#, ESLint and Prettier for frontend, TypeScript strict. Add configuration only in its authorized code stage.

## Verification and permissions

- Verify behavior with relevant checks; record actual results, not expected success. A build alone does not prove functionality.
- Run scripts/Test-Environment.ps1 only for environment checks. A failed DB check does not block LAB 0 or justify reinstalling the DB.
- Never store passwords, tokens, real connection strings or private source materials in Git. Do not read secrets unnecessarily.
- Do not install tools, change system/DB configuration, publish services, or create paid resources without scoped authorization.
- Inspect Git status and origin before Git writes. Do not commit, push, merge, reset, force push or modify main without the corresponding explicit authorization.
- Stage progression is lab0 -> lab1 -> lab2 -> lab3 -> report; preserve completed stage states. A local file is not saved on GitHub until a successful authorized push.
- Use UML for deployment diagrams. Do not use PlantUML. Mark planned cloud nodes as planned and keep the DB port private.
- Update relevant repository documentation and verification evidence when completing a stage. Do not start defense training unless requested.

## Commit cadence and current repository

- Working repository: `C:\AI-Workspace\Projects\laikina-letena-saitynai`; origin `https://github.com/Akva170/laikina-letena-saitynai.git`.
- Do not create intermediate commits or pushes during a single execution prompt. Complete the requested work and verification first; then create at most one final meaningful commit and push only within explicitly authorized scope.
- This rule supersedes older prompt or planning instructions requesting incremental commits. Read-only tasks require no commit.
- Preserve completed laboratory branches. Future LAB 2 work starts from the verified lab1 snapshot; do not mix later stages into lab1.
- Do not fabricate progress history, change commit dates, or import prior Git history into this repository.
