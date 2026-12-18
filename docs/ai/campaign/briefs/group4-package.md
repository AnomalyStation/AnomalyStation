# A group 4 package (computer A): one antagonist

You are a helper on Anomaly Station, an open-source port of SS13 (tgstation) to first-person 3D (Godot + C#). Your package is
one of group 4's, named by the lead: its plan is `docs/ai/specs/antagonists.md` (the antagonists still to port; the owner's
answers are D460). Read `docs/ai/campaign/helper-rules.md` first: its rules bind you, the sections "Work
already done on main", "Never revert our code to tg's behaviour" and "Context budget" above all (one part per helper).

## What
Your package's section in `antagonists.md`: its systems, its items (the inventory rows it closes), its tests and its visuals;
port them with tg's logic whole (D86), visuals and sounds with the mechanic (D142): the antagonist's sprites, overlays, flicks,
HUD, tgui windows (its AntagInfo window and any other) and sounds. How it enters the round (its Dynamic ruleset or event) is
part of it. A huge sprite is tg's sprite as an upright camera-facing picture until a model exists, with a row in
`required-models.md` (D460).

Computer B runs the department shifts (B35-B38, D445; `parallel.md`): keep out of the departments' job code, B's tests and
`round-departments.md`. A one-line caller your antagonist needs in such a file is fine; say so in your report. Anything the plan did not foresee that
needs an owner decision (D29): stop and report.

## Where
- Worktree `.claude/worktrees/<package, lower case>`, branch of the same name, made from `campaign` at its tip. Scratch:
  `$C/logs/<package>/`.

## Your numbers
The ranges `antagonists.md` section 6 gives your package (deviations, seeds, the not-translated section). Decisions: none
without the owner (ask the lead).

## Tests (your area only: no quick run)
Your own classes with seeds from your range; a gameplay test per mechanic a player sees; the lifecycle sweeps and
RegenerationTests; the test classes of the files you touch.

## Visual check
One shot script under `$C/logs/<package>/` from `tools/campaign/shots-template.sh` for what shows, its header saying what
each picture must show. Two or three key shots: one per new window and one per main visual effect; no frames that only
prove timing. Write the script, then run it yourself before you report
(`M=<worktree> tools/campaign/heavy.sh bash <script>`, in the background), and fix the script until each shot catches its
moment. Look only at crops; a fresh reviewer per train judges the pictures.
Clients' clocks differ by 1-4 s: when one client casts and another sees the effect, have the seeing client trigger the cast
on its own clock (`CASTER=Living` in `.claude/campaign/logs/a15/shots.sh`: the dev command `action <caster's key> TYPE`).
Source the env as `. "$(cd "$(dirname "${BASH_SOURCE[0]}")/../../../.." && pwd)/tools/campaign/env.sh"`.
The Godot client (`godot/Anomaly.Client.csproj`) is not in the solution: build it too when you touch `godot/`.

## Git
Your parts' commits on your branch (the train squashes them). The last part's code commit carries a plain name for the
package (`The revenant: ...`), a regen commit, if any, `Regenerate the types for ...`. No package ids in commit messages.

## Docs
- `antagonists.md`: your package's row noted in progress, then done; a short results paragraph under your package's section.
- `leftovers-inventory.tsv` and `not-translated.md`: your rows, matched by their whole site text. PORT-CHECKLIST.md (refresh
  it), DEVIATIONS.md, CHANGELOG.md, required-models.md as helper-rules says.

## Done means
Your package's items are ported, removed as stale or reclassified with their reason; your commits are on your branch; the
build is clean and your area's tests are green; the docs are current. Then report as helper-rules says.
