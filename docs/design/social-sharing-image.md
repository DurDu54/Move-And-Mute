# Social sharing image

- Tool: built-in image_gen (imagegen skill), generated 2026-10-27.
- Asset: `apps/web/public/images/social/move-and-mute-og.jpg`.
- Delivery: 1200 × 630 JPEG, 295,997 bytes. The generated 1730 × 909 PNG was resized and exported as JPEG for the social card; composition was preserved.
- Use: shared Open Graph and Twitter card for Turkish, English, and Spanish public pages.

## Final generation prompt

```text
Use case: ads-marketing
Asset type: dedicated Open Graph and Twitter social sharing card for the multiplayer browser puzzle game Move & Mute, one shared image for Turkish, English and Spanish pages.
Primary request: create a polished bespoke brand banner for Move & Mute that immediately communicates a calm collaborative jigsaw puzzle experience.
Canvas: landscape 1200 by 630 pixels, 1.905:1 aspect ratio. Opaque background.
Scene and subject: a beautifully arranged, partly completed jigsaw puzzle featuring an illustrated alpine lake and softly layered green mountains, with a few substantial loose pieces nearby, on a warm ivory tabletop. Several pieces are gently coming together to suggest people playing together. Use a tasteful editorial illustration with subtle paper grain, tactile beveled puzzle pieces and very soft shadows; sophisticated, calm, inviting.
Composition: wide balanced social card with the large exact brand wordmark on the left, and the puzzle composition occupying the right half. Keep all important content comfortably within a 70-pixel safe margin. The brand must be readable at thumbnail size. Plenty of breathing room, clear hierarchy, no visual clutter.
Palette: warm cream #f5f4ef and #fffefa, forest green #426b54, muted sage #e7eee7, dark green-gray #303833, a tiny warm amber accent. Match a quiet, modern casual game website.
Text verbatim: "Move & Mute" — render exactly these words and ampersand, in a refined dark forest green serif wordmark, large and crisp. No other text.
Constraints: this is a finished social image, not a website screenshot or product UI mockup. No browser chrome, no interface controls, no stock-photo look, no extra logos, no watermark, no hands or faces, no claims or slogans. Puzzle silhouette and wordmark should remain clear when cropped slightly.
```

## Integration and checks

`apps/web/shared/social-preview.ts` supplies the same Open Graph and Twitter fields to localized public pages and room invitations. The room server plugin adds generic translated invitation metadata to the initial client-rendered HTML without loading room data or creating a guest session. Room URLs remain noindex and exclude query parameters from the social URL. Room/player names, chat, and uploaded room images are not included in the card.

After `npm run build`, run `npm run check:social` from `apps/web`. This starts an isolated local production server with the application API unavailable and checks all three locales for home, room creation, and room invitations, root redirection, escaped URL handling, noindex, query removal, and image delivery. It checks the server responses a crawler can read; it does not exercise a real WhatsApp client or provider cache.

