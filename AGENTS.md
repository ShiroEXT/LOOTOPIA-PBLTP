# Lootopia — Automated Git Workflow Rules

Mandatory workspace rules for every agent session working inside `D:\unity\PBLTP\PBLTP`.

> This workflow is executed by the agent at the end of each completed task. It is **not** a background daemon or Git hook.

## 1. Repository & Branch Policy

- **Remote:** `origin` (`https://github.com/ShiroEXT/PBLTP.git`)
- **`main`:** Stable release branch. **Never** commit or push directly to `main`.
- **`development`:** Active integration branch for all features, fixes, balancing, UI, audio, refactors, performance changes, and assets.
- **Before modifying files:** Verify active branch is `development` (`git branch --show-current`). Never switch branches, change remotes, or force-push without explicit user approval.

## 2. Testing Gate (Before Every Commit)

Run verification matching the change before staging or committing:

1. Check `git status --short` and `git diff` to verify changes match the user request.
2. Validate Unity changes through Unity Editor, Play Mode, or the most appropriate available test method.
3. Check compilation errors, missing references, broken scripts, and relevant integration issues.
4. Never claim a feature passed testing unless testing was actually executed.

Domain-specific checks:

- **Boss AI / Enemy Combat:** verify player detection, attack variations, cooldowns, damage/i-frames, telegraph/recovery, death, and no stuck states.
- **Player Controller:** verify movement, jump, Dash charges/cooldown, HP, lives, and collision.
- **Economy / Crypto:** verify transactions, fees, balances, Lumen calculations, and anti-exploit guards.
- **UI / Localization:** verify navigation, interaction, and both ID/EN text updates.
- **Scenes / Prefabs:** verify scene opens cleanly with zero missing scripts/references and `0` console errors.

**If tests fail:** fix issues caused by the change if safe, then re-run testing. Do **not** commit known-broken work as completed. If Unity Play Mode cannot run or the failure cannot be resolved, do not commit automatically — report verification results and wait for user direction.

## 3. Automatic Commit Workflow

After completing **one** feature or task and passing tests:

1. Check `git status --short` and `git diff` (staged and unstaged).
2. Identify only the files modified for this specific task; leave unrelated user changes untouched.
3. Stage **only** task-related files explicitly (`git add <path>...`). Never use blind `git add -A` when unrelated edits exist.
4. Commit with a short, natural lowercase English message using:
   - `[system name] update` (for additions, improvements, balancing, refactors, or asset changes)
   - `[system name] fix` (for bug fixes)
   - **Rules:**
     - Lowercase English, **2–4 words max**.
     - Do **not** use Conventional Commit prefixes (`feat:`, `fix:`, `refactor:`, `balance:`, etc.).
     - Do **not** write long sentences or list every detail in the commit message.
     - Name the primary/dominant system changed (if multiple systems are touched, pick the dominant one).
     - Avoid generic names like `project update`, `various changes`, or `latest update` when a specific system name fits.
   - **Examples:** `ai update`, `enemy update`, `boss update`, `combat update`, `player update`, `movement update`, `economy update`, `crypto update`, `market update`, `ui update`, `audio update`, `asset update`, `scene update`, `animation update`, `inventory update`, `merchant update`, `bug fix`, `performance update`, `git workflow update`.
   - **Mapping:**
     - Boss AI changes → `boss update`
     - Enemy attack additions → `enemy update`
     - Dash changes → `movement update`
     - Cryptocurrency balancing → `crypto update`
     - Marketplace transaction fixes → `market update`
     - Wallet UI changes → `ui update`
     - SFX additions → `audio update`
     - Inventory bug fixes → `inventory update`
5. Keep **one commit per completed feature or task**. Do not bundle unrelated work into a single commit.

## 4. Automatic Push Workflow

Immediately after a commit succeeds on `development`:

1. Confirm `git branch --show-current` outputs `development`.
2. Run `git push origin development` (never `--force` or `--force-with-lease`).
3. Verify the push succeeded before telling the user changes are backed up on GitHub.
4. On merge conflict, diverged remote, or authentication failure: **stop immediately**, report the error, and do not modify credentials or force-push.

## 5. Unity Project Safety

- **Keep tracked:** `Assets/`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/`, and all matching `.meta` files.
- **Never commit:** `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, or IDE caches.
- Never delete `.meta` files independently of their assets.
- Never force-add ignored files (`git add -f`) without checking first.
- Check large binary assets; use Git LFS where configured (`git lfs status` / `.gitattributes`).

## 6. Protect User Changes

- Never run `git reset --hard`, `git clean`, `git push --force`, or discard user modifications.
- Never overwrite files with unapproved external changes; stop and ask first if unexpected changes or conflicts appear.
- Never commit directly to `main`, change `origin`, or delete branches.

## 7. Mandatory Post-Task Git Workflow

Execute Testing → Commit → Push automatically **without waiting for extra instructions** after completing any of the following task types:

- New features
- Bug fixes
- Gameplay and balancing changes
- UI/UX changes
- Asset additions or updates
- Audio and SFX changes
- Refactoring and optimization
- Unity configuration or project settings changes

## 8. Handling Failed, Interrupted, or Offline Tasks

- **Incomplete task or failing tests:** do **not** create a commit claiming the feature is complete, and do **not** push unvalidated changes. Report the cause and affected files clearly, then resume the workflow once resolved.
- **GitHub or network outage after passing tests:** keep the commit saved locally on `development`. Never claim the push succeeded; clearly report that the commit is local only and push must be retried later.
- **Conflicts, unknown external changes, or unsafe Git state:** stop automatic actions and ask the user for confirmation.

## 9. Mandatory Final Report Format

End every completed task with this concise report (never fabricate commit hashes or claim a push succeeded before verifying it):

```markdown
**Task:** <feature or fix name>

**Testing:**
- Status: Passed / Failed / Partially Tested
- Metode pengujian: <what was run>
- Error yang ditemukan: <none or exact errors>

**Git:**
- Branch: development
- Commit: <real short hash or Not Performed>
- Commit message: <message or N/A>
- Push: Success / Failed / Not Performed
- Remote: origin/development
- Working tree: Clean / Has Remaining Changes

**Notes:**
- <important changes>
- <unresolved issues, if any>
- <manual testing still needed, if any>
```

## 10. Priority Rule

- These rules are permanent for every Antigravity session opening `D:\unity\PBLTP\PBLTP`.
- Do not wait for the user to ask for testing, commit, or push on completed tasks.
- If the user **explicitly** instructs that a specific change must not be committed or pushed, follow that specific user instruction.
