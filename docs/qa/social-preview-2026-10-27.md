# Social preview validation — 2026-10-27

## Scope and environment

Dedicated social image and complete localized Open Graph/Twitter metadata for the public home, localized room-creation pages, and `/room/{code}`, `/oda/{code}`, `/sala/{code}` invites. Rooms remain client rendered and noindex. All testing was local; no production room, real WhatsApp message, deployment, or provider-cache behavior was tested.

- Production build: bundled Node.js runtime; `npm run build` passed.
- Automated production HTTP check: `npm run check:social` passed for nine localized home/create/room responses, root redirection, encoded invite-path escaping, query removal, image delivery, and room noindex/no-store. The spawned server used an unavailable application API to confirm preview generation does not require room data or a guest session.
- Desktop host: independent Chrome browser; disposable room FV97W8, guest OG Host, Triangles/48.
- Mobile guest: separate IAB cookie context, guest Deniz, 390×844 viewport. CUA pointer input was available; real touch was not.

## Observed player checks

Independent host/guest agents observed successful room creation, invite join, two connected guests, chat delivery in both directions, two dragged pieces visible on both boards, and refresh persistence of the same room, guests, chat, and moved pieces. Moving the pieces did not prove final correct placement or a complete puzzle solve. The owner saved next-puzzle Hexagons/96 settings while the active Triangles/48 puzzle remained unchanged. The guest did not receive owner controls.

Voice approval/signaling UI worked; microphones stayed off. Actual microphone delivery and audible playback were not tested. Reporting is still a design preview that explicitly says no report was sent or stored. Image upload was not exercised in this run.

The desktop agent checked room → home → create navigation: one current OG title/image/url, no stale invite metadata, and no residual room noindex on public pages.

## In-scope defect and rerun

The language picker could change translated UI while Vue Router treated the same room's alias as duplicate navigation, leaving the old `/room`, `/oda`, or `/sala` path. This made the client title language inconsistent with `og:locale` and the first-response card. `SiteHeader.vue` now requests forced route navigation for the translated room alias.

The independent agents hit their usage limit before returning their final reruns. The implementation agent then verified the affected behavior using Chrome and the separate IAB guest context: EN → TR → ES → EN produced the correct path, document language, single generic OG title, OG locale, and query-free OG URL. The 390×844 guest layout was also checked for language transitions and a connected restored room. Chrome room → home → create retained only the destination page's OG tags, and the public pages remained indexable. No real touch or audio pass is inferred from these checks.

## Existing findings outside this metadata change

- **P2 — mobile fullscreen board shrinks:** IAB at 390×844, room FV97W8, zoom 120%, select Full screen. The board rendered around 79×171 in the upper-left of a black viewport instead of filling it. Exit fullscreen restored the normal layout. This was also reported in the earlier player QA.
- **P3 — microphone status wording:** mobile voice-approved guest with microphone off could see a drawer heading saying microphone on while the explanatory line said it was off. Actual audio behavior was not verified.
- **P3 — technical report reasons:** a technical report still offers player harassment/spam reasons; submission is not implemented, as the preview explicitly states.

These are not treated as successful release checks. Full actual-touch gameplay, audible two-browser voice, a complete puzzle solve, upload regression, production TURN, capacity, and final privacy-notice completion remain separate requirements.
