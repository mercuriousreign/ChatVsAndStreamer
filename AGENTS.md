# Agent Standards for ChatVsAndStreamer

These rules apply to every AI agent working in this repository. The developer owns all git
operations. Follow these rules unless the developer explicitly overrides one in the current
message.

## 1. Git: the developer commits and pushes

- Do **not** run `git commit`, `git push`, `git merge`, `git rebase`, `git reset`, `git tag`,
  `git stash`, `git cherry-pick`, or `git revert`.
- Do **not** create, rename, or delete branches, and do **not** change remotes.
- Do **not** stage files (`git add`, `git rm --cached`) unless the developer asks.
- Do **not** discard or overwrite local changes (`git checkout -- <file>`,
  `git restore`, `git clean`) unless the developer asks.
- Read-only commands are fine: `git status`, `git diff`, `git log`, `git show`, `git branch`.
- When the work is ready, say which files changed and stop. The developer will commit.
- An explicit request in the current message is required before any of the above. A request
  from an earlier message does not carry over.

## 2. Unity project safety

- Never delete assets, scenes, prefabs, or `.meta` files without asking.
- Every new script or asset needs its `.meta` file. Give it a unique 32-character GUID.
  Never copy a GUID from another asset.
- Scene and prefab files (`.unity`, `.prefab`) are YAML. Edit them only when the change is
  small and clear. Verify the result after editing (block count, references, no broken YAML).
- Tell the developer to close Play mode before saving scenes. Do not save scenes from Play mode.
- After C# changes, run `tools/compile-check.sh`. It must print `Compile OK` before the work is
  reported as done. It does not need the Unity Editor to be open.
- Do not rename serialized fields without checking the scenes and prefabs that reference them.
  Renaming breaks Inspector values.

## 3. Code changes

- Keep changes small and focused on the request. Do not refactor unrelated code.
- Do not change behavior the developer did not ask about.
- Do not add dependencies or packages without asking.

## 4. Documentation

- All project documentation goes in the `docs/` folder as Markdown.
- When behavior changes, update the matching doc in the same change.
- Docs describe how the game works now, not history or plans.
- Use backticks for file, class, and scene names.

## 5. Reporting

- State clearly what was changed and which files were touched.
- Say what was **not** tested. Code that compiles has not been played. Say so.
- Do not claim a feature works in Unity until the developer has confirmed it in Play mode.
- When something needs a decision from the developer, ask instead of guessing.
