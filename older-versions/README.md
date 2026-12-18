# Older versions

The original Offline DAoC repository, `shadowofze/OfflineDAoC`, closed in November 2026, and its
release pages went with it. Byte-identical copies of the 0.36 to 0.37c release files (checked against the
original SHA256SUMS) are kept at [chris4aker/OfflineDAoC-base-files](https://github.com/chris4aker/OfflineDAoC-base-files/releases),
and the `Get-OfflineDAoC.ps1` in the folder above downloads from there. Run the helper for the version you want:

| Version | Release page | Helper |
|---|---|---|
| 0.36 (classic classes only) | [v0.36 (copy)](https://github.com/chris4aker/OfflineDAoC-base-files/releases/tag/v0.36) | `DOWNLOAD-AND-PLAY-v0.36.cmd` |
| 0.36b with Sluaghbinder | [v0.36b (copy)](https://github.com/chris4aker/OfflineDAoC-base-files/releases/tag/v0.36b) | `DOWNLOAD-AND-PLAY-v0.36b.cmd` |
| 0.36c, both clients | [v0.36c (copy)](https://github.com/chris4aker/OfflineDAoC-base-files/releases/tag/v0.36c) | `DOWNLOAD-AND-PLAY-v0.36c.cmd`, `ADD-NEW-CLIENT-TO-0.36-OR-0.36b.cmd` |
| 0.35 "Claude Takeover III" | v0.35 (no longer online) | `DOWNLOAD-AND-PLAY-v0.35.cmd` |
| 0.35b with Sluaghbinder | v0.35b (no longer online) | `DOWNLOAD-AND-PLAY-v0.35b.cmd` |
| 0.34 "Claude Takeover II" | v0.34 (no longer online) | `DOWNLOAD-AND-PLAY-v0.34.cmd` |
| 0.34b with Sluaghbinder | v0.34b (no longer online) | `DOWNLOAD-AND-PLAY-v0.34b.cmd` |
| 0.33 "Claude Takeover" | v0.33 (no longer online) | `DOWNLOAD-AND-PLAY-v0.33.cmd` |
| 0.33b with Sluaghbinder | v0.33b (no longer online) | `DOWNLOAD-AND-PLAY-v0.33b.cmd` |
| 0.32 Darkness Falls beta | v0.32 (no longer online) | `DOWNLOAD-AND-PLAY-v0.32.cmd` |
| 0.32b with Sluaghbinder | v0.32b (no longer online) | `DOWNLOAD-AND-PLAY-v0.32b.cmd` |
| 0.31 / 0.31b | v0.31 (no longer online), v0.31b (no longer online) | `DOWNLOAD AND PLAY.cmd`, `DOWNLOAD AND PLAY v0.31b.cmd` |
| 0.3 | v0.3 (no longer online) | `DOWNLOAD AND PLAY v0.3.cmd` |

The helpers in this folder run from a clone of this repository and use the shared `Get-OfflineDAoC.ps1` in the
folder above. Only 0.36, 0.36b and 0.36c can still be downloaded: the files of 0.3 to 0.35b were not copied before the
original repository closed, so their helpers now stop with a download error.

Their source is on the release branches (`release/v0.31-maintenance`, `release/v0.31b-sluaghbinder`,
`release/v0.32-darkness-falls`, `release/v0.32b-sluaghbinder-darkness-falls`,
`release/v0.33-claude-takeover`, `release/v0.34-claude-takeover-ii`,
`release/v0.35-claude-takeover-iii`, `release/v0.36`) and tags, and their
notes are in [docs/history](../docs/history/).

0.36 / 0.36b / 0.36c are also the base the 0.37 updates apply to. To move a save from any older version into 0.37 (or 0.37b / 0.37c), see [TRANSFER-PROGRESS.md](../docs/TRANSFER-PROGRESS.md).
