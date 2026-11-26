---
description: How to search the Blind Delivery codebase on Windows
---
Search the Blind Delivery codebase with the dedicated glob / grep / read tools, not broken shell chains. Never use `dir /s /b`, `find ... | xargs grep`, `head` or `type ... | find`; use glob for paths, grep for content (with `-E` for alternation), and quote paths containing spaces. Remember: there is no player-controlled movement code — "character movement" means the AI-driven fixed-step simulation. Target: $ARGUMENTS
