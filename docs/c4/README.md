# C4 model

Three levels of the [C4 model](https://c4model.com/) for the Banking Ledger, each in its own file
so a reader can zoom to the level they need. Diagrams are [Mermaid](https://mermaid.js.org/syntax/c4.html)
`C4Context` / `C4Container` / `C4Component` blocks — they render inline on GitHub. If your viewer
doesn't render Mermaid, paste the fenced code block into [mermaid.live](https://mermaid.live).

- [**Context**](context.md) — the ledger and the actors/external systems around it, including the
  systems explicitly out of scope (payment processing, auth, card issuing, FX, AML/KYC, fraud
  detection — see the BRD's scope section).
- [**Container**](containers.md) — the API process and PostgreSQL, and where the outbox's eventual
  external consumer fits.
- [**Component**](components.md) — inside the API container: endpoints, the CQRS dispatchers,
  command/query handlers, the domain model, and the outbox dispatcher.

There is no code-level (Level 4) diagram — at this size the source tree navigates better than a
class diagram would; see each project's own `README.md` instead.
