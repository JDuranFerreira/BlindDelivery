# Issue tracker — Blind Delivery

- **Tracker**: GitHub Issues
- **Repository**: https://github.com/JDuranFerreira/BlindDelivery.git
- **CLI**: `gh` (verify with `gh auth status` from this project directory)
- **Labels**: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`
- **Spec label**: `ready-for-agent`

## Conventions

- `/to-spec` publishes one spec issue and applies `ready-for-agent`.
- `/to-tickets` creates child issues of the spec with native blocking links:
  `gh issue create --parent <spec> --blocked-by <ids>`.
- Each ticket is a tracer bullet sized for one fresh session, with acceptance
  criteria that fail at the base commit and no file paths or line numbers.
- Tickets produced by `/to-tickets` are already agent-ready; do not triage them.

## Domain docs

- `GLOSSARY.md` at the project root; ADRs in `docs/adr/`.
