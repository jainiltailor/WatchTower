# Git Workflow

Each project has its own repository and follows these rules.

## 1. Branches

`main` always works. Nobody commits to it directly after the first setup commit. Each task gets a short-lived branch, which is deleted after merging.

Format: `type/issue-number-short-name`

| Type | Use for | Example |
|---|---|---|
| `feature/` | New behaviour | `feature/2-targets-and-checks` |
| `fix/` | Bug fixes | `fix/20-check-timeout` |
| `chore/` | Setup and tooling | `chore/1-project-setup` |
| `docs/` | Documentation only | `docs/14-readme-and-demo` |
| `test/` | Tests only | `test/12-failure-drills` |

## 2. Commits

Format: `type(area): what this commit does`

- Types: `feat`, `fix`, `test`, `docs`, `refactor`, `chore`, `ci`, `perf`
- Areas: `checker`, `config`, `metrics`, `k8s`, `infra`, `alerts`, `dashboard`, `drills`, `ci`, `docs`
- Start with a lowercase verb: "add", not "added" or "adds"
- Keep the first line under 72 characters, with no full stop
- One logical change per commit, and it must build
- If the reason is not obvious, explain why in the body

| Good | Avoid |
|---|---|
| `feat(checker): report timeouts as a failure reason` | `update code` |
| `fix(alerts): stop target-down firing during restarts` | `bug fixed` |
| `test(alerts): cover slow responses staying quiet` | `final changes 2` |

## 3. Before every commit

1. `dotnet build` has no errors or warnings
2. `dotnet test` passes
3. If `infra/` changed: `terraform fmt -check` and `terraform validate` pass
4. If manifests changed: `kubeconform` passes
5. If alert rules changed: `promtool check rules` and `promtool test rules` pass
6. `git status` lists only the files you expect
7. `git diff --staged` has been read
8. No passwords, keys, webhook URLs, Terraform state or kubeconfig files are included

## 4. Pull requests

The title uses the commit format. The description uses this template:

```markdown
## What
One or two sentences on what changed.

## Why
The problem this solves.

## How it was tested
- [ ] Automated tests pass
- [ ] Run locally

Closes #ISSUE
```

Read the Files changed tab before merging. Choose **Create a merge commit**, so the branch and its commits stay visible in the history. Then delete the branch.

## 5. Issues and board

- One issue per task, all created before work starts
- Labels: `feature`, `bug`, `docs`, `infra`, `test`
- Each issue belongs to a release milestone, such as `v0.1.0`
- Board columns: Backlog, Next, In progress, In review, Done

## 6. Releases

- One release when its milestone is complete, tagged on `main`
- Tags: `v0.1.0`, `v0.2.0`, `v0.3.0`, then `v1.0.0`
- Release notes: Added, Changed, Fixed, Known issues

## 7. If something goes wrong

| Problem | Command |
|---|---|
| Wrong message on the last commit, not pushed | `git commit --amend -m "new message"` |
| Staged the wrong file | `git restore --staged path/to/file` |
| Undo the last commit but keep the work, not pushed | `git reset --soft HEAD~1` |
| Undo a commit already pushed | `git revert COMMIT_ID` |

Never force-push to `main`. If a password, key or webhook URL is ever pushed, replace it immediately, because deleting the commit does not make it safe.
