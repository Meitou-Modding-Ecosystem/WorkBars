# Agent instructions

A [MeitouClient](https://github.com/Meitou-Modding-Ecosystem/MeitouClient) code mod repo in the Meitou-Modding-Ecosystem org. GPL-3.0-or-later.
`CLAUDE.md` is canonical; keep `AGENTS.md` identical. Everything above `## This repo

- Work Bars (`WorkBars/`, mod id `work.bars`, slug `work-bars`; docs `docs/work-bars.md`): a progress bar over characters working a machine,
  through the engine's `CharacterCold.ModTaskBar` (upstream). Pure code, no records (`WorkBars.mod` ships empty). No frameworks: `engine`
  follows the newest upstream tag (`engine-update.yml`).
