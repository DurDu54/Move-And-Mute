# Two-player QA workflow

This workflow uses two independent guest players to validate the shared room as a product, not merely as a collection of isolated pages. The agents report to the implementation agent; they do not change source code. Their project profiles are `.codex/agents/player-desktop-host.toml` and `.codex/agents/player-mobile-guest.toml`.

## Test players

| Player | Session | Primary perspective |
| --- | --- | --- |
| Desktop host | Desktop browser, independent cookie/context | Creates and owns the room; configures the puzzle and invites another player. |
| Mobile guest | Mobile browser viewport/touch, separate cookie/context | Joins through the host's invite and plays as a non-owner. |

These are ephemeral guest sessions. They must not create or imply accounts, login, persistent profiles, or test-only identity features in the product.

## Regression scope

Run the complete scope on each implementation completion that touches room, puzzle, invite, player, chat, voice, report, upload, or responsive gameplay behavior. Both profiles collaborate on one disposable room but retain independent browsers, cookies, and player identities.

1. **Room lifecycle:** create, join by invite, guest name, host/guest role, refresh, reconnect, and restore the same room and latest server-approved puzzle snapshot.
2. **Puzzle play:** board and image render, selectable geometry/count, tray open/close and paging, reference image, zoom/fullscreen, desktop drag, mobile touch drag, server-validated placement, remote live drag/drop, and recovery after refresh/reconnect.
3. **Host and room controls:** owner settings, non-owner restrictions, rule changes during an active puzzle, membership updates, copy/share invite URL, locale-specific room route, and visible connection/synchronization states.
4. **Social collaboration:** chat history, send validation, real-time delivery in both directions, reload persistence, report submission/result, and voice join/leave/media/signaling between both players.
5. **Uploads:** validate image selection/upload, server acceptance/rejection, rendered puzzle image on both clients, and room/puzzle recovery.
6. **Accessibility/localization where affected:** keyboard-operable non-game controls, accessible names, readable errors, and tr/en/es strings for changed UI.

For capabilities not present end-to-end, report `NOT IMPLEMENTED` and the observed UI/API evidence. Current known placeholders include custom image upload, voice signaling/media, and report submission; re-check them each time because implementation may have changed. A UI toggle, preview, or success screen without a real server-side flow is not a pass.

## Execution and handoff

1. The implementation agent finishes the change and starts/identifies the local API, web client, and disposable test environment.
2. Start both player agents in parallel. Give the desktop host the test URL and have it create a new disposable room; pass only that room invite URL to the mobile guest agent.
3. Each agent exercises the regression scope from their perspective. Keep the environment local or explicitly designated for testing; do not use production, real users, or real personal data.
4. Both agents return independent findings. The parent implementation agent combines duplicates, keeps disagreements visible, and classifies findings as defect, not implemented, environment blocker, or suggestion.
5. Severity: **P0** data loss/security or unusable service; **P1** core gameplay or room/social flow blocked; **P2** important feature degradation or repeated friction; **P3** polish/minor issue.
6. The implementation agent fixes in-scope defects and asks both players to rerun affected cases plus the shared-room smoke flow. The work is complete only when no P0/P1 defect remains, remaining P2/P3 items are disclosed, and unimplemented release requirements are clearly listed.

## Report format

```text
Player profile: Desktop host | Mobile guest
Environment and viewport:
Scenarios exercised:
Passed (only directly observed):
Findings:
  - Severity / title
    Reproduction:
    Expected:
    Actual:
    Evidence:
Not implemented:
Blocked scenarios and reason:
Suggestions:
```

Do not claim a browser, form factor, scenario, or load target was tested unless it was actually exercised. The two-player browser regression does not establish the separate 1,000-concurrent-player capacity goal; that requires a representative single-server load test and measured results.
