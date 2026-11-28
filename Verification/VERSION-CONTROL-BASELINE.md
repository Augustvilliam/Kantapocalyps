# Version-control baseline verification — 2026-11-28

## Baseline identity

The existing implementation is **0.1.2 — Local Root Seeking**, incorporating the
completed 0.1 prototype and 0.1.1 Passive Fruiting patch. The user selected the
accurate annotated release tag `v0.1.2`; no artificial historical 0.1.1 tag is created.
The initial commit retains the requested message
`chore: establish v0.1.1 Unity project baseline`; the tag annotation and project
documentation explicitly identify the included 0.1.2 functionality.

Early unverified 0.2A work from before the Git setup request was preserved in the
local ignored `.local-backups/deferred-0.2a-before-git.zip`, then the assistant's
gameplay changes were reversed. The archive includes full modified source files
and the initial 0.2 planning documents. Review changes against the baseline before
reapplying; do not overwrite the permanent Git rules added afterward. This local
archive is not part of the repository or a clone. All 0.2 phases remain planned.

## Fresh Unity check

Unity **6000.3.11f1** was launched in batch mode using the existing entry point:

```text
Unity.exe -batchmode -projectPath <project> -executeMethod Kantarellworld.Tests.RootSeekingVerification.RunAll -logFile <project>/unity-git-baseline.log
```

The suite exited with **code 0** and `PATCH_012_ALL_CHECKS_PASSED`.
All **288 checks** passed: the existing 214 baseline/passive checks plus 74 local
root-seeking checks. The run covers graph reachability, incomplete/invalid edges,
terrain validation, health, reconnection, manual growth/spores, camera interaction,
reset, passive fruiting, progressive root growth and seeking cancellation.
No compilation errors or runtime exceptions were reported.

The first sandboxed attempt stopped before licensing initialized. A fresh run
outside that sandbox completed successfully; no failed 0.2 run is treated as
baseline evidence. Detailed local logs remain ignored. Existing verification PNGs
are retained as small review artifacts; they are not runtime dependencies.

## Repository checks

- No project-local Git history existed. A separate ancestor repository in the
  user profile was left untouched; this Unity project has its own `.git` root.
- Generated Unity/IDE directories, local backups, build output and logs are ignored.
- Track Assets, relevant metadata, Packages (including lockfile), ProjectSettings
  and documentation. `Assets/_Project/Art/Generated` contains required serialized
  scene meshes, so it must remain tracked despite its name.
- Unity already uses Visible Meta Files and Force Text (`m_SerializationMode: 2`).
- Text normalization and binary rules are explicit. No existing binary requires
  Git LFS; the largest project file is the approximately 0.8 MB text scene.
- Staged paths and text were reviewed for generated files, credentials and secret
  token patterns before the initial commit. This is a practical review, not a
  guarantee that every conceivable secret format can be detected.
- The user-supplied `origin` is configured locally; no remote repository was
  created, contacted for publishing, or pushed to during setup.

## Manual verification still pending

Existing documentation records user playtests of 0.1 and functioning 0.1.1.
No fresh manual Unity Editor playtest was performed during Git setup. In particular,
real-time 90–180-second passive fruiting and the 0.1.2 root-seeking interaction still
need human feel/pacing checks. Automated checks establish the tested baseline;
they do not establish that version 0.2 progression is enjoyable or implemented.
