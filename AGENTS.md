# AuthNet Agent Instructions

## Project Context

Before making architecture, package structure, authentication, persistence, or public API changes, read:

- `docs/next-iteration-context.md`
- `docs/architecture-context.md`
- `docs/product-decisions.md`
- The relevant section of `docs/functional-requirements.md`

## Architecture Context Maintenance

Keep `docs/architecture-context.md` compact and current as the project evolves.
Keep `docs/next-iteration-context.md` compact and current when finishing a meaningful implementation milestone.

Update it when:

- A major architecture decision changes.
- A package/project is added, removed, or renamed.
- Authentication, persistence, UI, or external provider strategy changes.
- A deferred feature becomes active scope.
- A new development command or test command becomes canonical.

Do not expand it into a full spec. Prefer short bullets and links to detailed docs.

## Planning Artifact Naming

Name planning and task artifacts by slice number so progress is traceable:

- `tasks/slice-02-plan.md`
- `tasks/slice-02-todo.md`

If a slice needs phase-specific artifacts, include both slice and phase:

- `tasks/slice-02-phase-01-plan.md`
- `tasks/slice-02-phase-01-todo.md`

## Context Management

### Context

Maintain a `context.md` file as the project's working memory.

Update `context.md`:

* At the end of every iteration.
* Whenever a significant decision is made.
* Whenever enough progress has been made that the current project state should be preserved.

The file must represent the **current state** of the project from both:

* **Product perspective** (vision, actors, features, requirements, priorities, open decisions).
* **Technical perspective** (architecture, implementation status, database, APIs, integrations, completed work, outstanding tasks, technical decisions, known issues).

Guidelines:

* Record the current truth, not the full history.
* Keep entries concise, compact, and machine-friendly.
* Prefer structured Markdown with clear headings and bullet lists.
* Remove obsolete information instead of accumulating stale notes.
* Preserve important decisions and assumptions.
* Include only information that is likely to help future iterations.
* Avoid verbosity, explanations, or duplicated content.

### User Manual

Maintain `docs/user-manual.md` as a concise user-facing manual.

Update it when:

* A user-visible page, workflow, endpoint, command, or development operation changes.
* A feature becomes usable or is intentionally deferred.

Guidelines:

* Keep it brief and practical.
* Do not duplicate detailed specs.
* Prefer current usage over implementation history.
* Create it if it is missing.
