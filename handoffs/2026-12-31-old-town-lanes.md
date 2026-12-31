# Handoff: Old Town lane repair, 2026-12-31

Branch: `codex/old-town-heights` in `.worktrees/maps`.

What changed:
- Branch lanes now begin and end flush with the street, have open edges, and stay level until fully outside the street edge. Vertical ramps happen outside the street; the canal never dips beneath the street deck.
- Branch blocks require at least 4 m of street width. The main roof gap is capped at 2.7 m, with a separate optional elevated jump spur and coin line.
- Gate pillars and the drawbridge moved clear of the riding lines. The collector now has a hood, coat, ledger, boots, and a lit warning beacon.

Tests: updated multi-seed logic checks cover clear width, open lane entries, no in-street ramps or drops, ramp slope, and main/bonus roof gaps. One targeted EditMode attempt was made on `f2bc9ba`; Unity timed out after 74.85 seconds waiting for licensing and refused the license-client channel before tests ran. Stopped after this attempt as requested. No test XML was produced.

Merge status: the brief requires merging local `test/old-town-on-physics`. Automatic review rejected the merge because it also imports broad `feature/crisp-physics` changes and an earlier instruction prohibited merging that engine branch. The physics branch is still unmerged; lane changes on this branch are based on the existing source. Do not bypass that review.

Not proven: route tests, new-physics ride completion, player build, and screenshots. No push or pull request was opened.
