# Project: Echi delle Divinità

## Game direction

- Read the game vision in `README.md` when planning gameplay or design changes.
- The player is a human sovereign governing a village that can grow into a kingdom.
  Frame player actions as work assignments, priorities and government decisions
  with consequences for the community.
- Villagers carry out daily activities autonomously. Requests from inhabitants
  and meaningful choices are the intended direction; their systems are not yet implemented.
- Deities belong to the setting and villagers' culture. Do not frame the player
  as a deity or assume player-controlled miracles. Keep the title Echi delle Divinità.
- Treat the opening progression as an intended tutorial leading into village
  management. Distinguish planned tutorial and governance features from implemented
  prototype mechanics; see `README.md` and `RESEARCH_DESIGN.md` for current scope.

## Git

- Commit automatically after completing each logical unit of work. No separate authorization is needed for commits.
- Commit messages must follow [Conventional Commits](https://www.conventionalcommits.org/): `<type>(<optional scope>): <description>`.
  - Types: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
  - Use the imperative mood, lowercase description, no trailing period.
  - Mark breaking changes with `!` after the type/scope or a `BREAKING CHANGE:` footer.
- Commit only files related to the change. Leave unrelated modifications, including Unity reimport churn in `.meta` files, uncommitted.
