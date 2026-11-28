# Project: Echi delle Divinità

## Git

- Commit automatically after completing each logical unit of work. No separate authorization is needed for commits.
- Commit messages must follow [Conventional Commits](https://www.conventionalcommits.org/): `<type>(<optional scope>): <description>`.
  - Types: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
  - Use the imperative mood, lowercase description, no trailing period.
  - Mark breaking changes with `!` after the type/scope or a `BREAKING CHANGE:` footer.
- Commit only files related to the change. Leave unrelated modifications, including Unity reimport churn in `.meta` files, uncommitted.
