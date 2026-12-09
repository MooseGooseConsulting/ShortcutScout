# Docs

These five files used to overlap without saying which one wins. This is that answer.

**Code and tests are the truth. These files describe them.** A doc line that contradicts a
passing test is a bug in the doc. That rule used to point the other way — the docs were
declared authoritative — and the result was prose that confidently described a design the app
no longer had (motion only while invisible; a schema that did not exist) and a test count
nobody re-counted.

| File | Describes | Update it when |
|---|---|---|
| [`../README.md`](../README.md) | What the app is, how to run it, and *why* the design is what it is | Behaviour or the run commands change |
| [`../SPEC.md`](../SPEC.md) | The original 13-point brief | Never — it's the historical input, not a status report |
| [`REQUIREMENTS.md`](REQUIREMENTS.md) | Point-by-point status against `SPEC.md`, with re-runnable evidence | Any requirement changes status |
| [`CONFIG.md`](CONFIG.md) | Every config key, the reveal rules, and knobs that don't exist yet | A key is added/renamed, or a rule changes |
| [`NEXT.md`](NEXT.md) | **Open work only** | Something ships — then delete it here and fold the outcome into README/CONFIG |

Rules that keep these from drifting:

- **A behaviour change and its doc line go in the same PR.** Not a follow-up.
- A shipped item does not stay described as a plan. It moves into `README.md` (behaviour) or
  `CONFIG.md` (keys) and is removed from `NEXT.md`.
- `REQUIREMENTS.md` is the only place statuses live, and a status needs evidence you can
  re-run — a test name, a trace line, or a `tools/` script. Name the test, not just the claim.
- `SPEC.md` is frozen. If a requirement needs to change, change `REQUIREMENTS.md`'s reading of
  it and say why.
- `DocsTests` enforces the mechanical part: README's test count must match the suite, and
  `CONFIG.md` and the JSON Schema must match the code's key names. Do not weaken those tests to
  make a doc edit pass; change the doc.

Not yet written: a standalone architecture note — currently the design rationale lives in
`README.md`. Contributor conventions (build/test/verify) live in `../AGENTS.md`.
