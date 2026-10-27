# Logo, icons, and mobile installation

The user selected the supplied “Move & Mute · Logo, ikon ve favicon” reference.
The vector artwork follows its aligned, rounded puzzle pieces and colors:
forest green (`#416652`), sage (`#9bb29f`), light sage (`#b7cbb9`), warm white
(`#fffefb`), and dark lettering (`#2c342f`). The main logo has a transparent
background and a green/sage symbol; the inverse uses warm white/light sage.
The app icon places that inverse symbol on a rounded green tile. The favicon
uses two warm-white pieces with a clear green seam for small-size readability.

## Deliverables

| File | Use |
| --- | --- |
| `apps/web/public/brand/symbol.svg` | Transparent two-color puzzle symbol |
| `apps/web/public/brand/mark.{svg,png}` | 128 px brand/app icon with a rounded green background |
| `apps/web/public/brand/logo.svg` | Transparent horizontal logo; lettering is outlined to preserve its appearance without a font download |
| `apps/web/public/brand/logo.png` | Transparent 1536 × 320 horizontal logo |
| `apps/web/public/brand/logo-inverse.{svg,png}` | Transparent inverse logo for dark backgrounds, with outlined lettering |
| `apps/web/public/favicon.svg` | Simplified, single-color browser favicon |
| `apps/web/public/favicon.ico` | Browser fallback containing 16, 32, and 48 px images |
| `apps/web/public/icons/favicon-{16,32,48}.png` | Small raster exports |
| `apps/web/public/icons/app-{192,512}.png` | Regular application icons |
| `apps/web/public/icons/app-maskable-{192,512}.png` | Opaque, full-bleed green application icons for OS masking |
| `apps/web/public/apple-touch-icon.png` | Opaque 180 px iOS icon; iOS applies its own corner mask |
| `docs/design/brand-preview.{svg,png}` | Review sheet showing the palette, logo, favicon sizes, and app icons |
| `docs/design/moveandmute-brand.zip` | Download bundle with logo, favicon, icons, manifests, and the review sheet |

The maskable icons keep the foreground within the centered safe circle whose
radius is 40% of the image width. Do not add transparent outer corners to them
or to the Apple icon. The regular icon has rounded transparent outer corners.
When changing the symbol, update the horizontal logo and regenerate the raster
exports and favicon from the same vector geometry; assets are checked in and
do not require a runtime image library, external font, or CDN.

The shared site header renders the complete horizontal SVG so the symbol,
spacing, and outlined lettering stay consistent with the selected reference.
The install card and manifests use the separate square application icon.

## Installation behavior

- `public/manifests/{tr,en,es}.webmanifest` provides localized descriptions and
  launch URLs (`/tr`, `/en`, `/es`). All use the same stable app ID `/`, scope
  `/`, and `display: standalone`. The scope includes translated room routes.
- `app.vue` selects the manifest from the current locale, with explicit handling
  for `/oda/`, `/room/`, and `/sala/` before room initialization. A room code or
  guest identifier is never stored in a manifest or launch URL.
- Global head tags link the favicon and Apple icon and configure the app name,
  theme color, and iOS standalone/status-bar behavior. The default viewport
  retains automatic safe-area insets; this change does not enable edge-to-edge
  rendering or change the room's gameplay layout.
- The client plugin captures `beforeinstallprompt` throughout the app. The
  home-page install control appears when the browser supplies that event, invokes
  the native prompt from a user click, handles dismissal and failure, and hides
  in an installed standalone window. It does not open prompts automatically.
- iPhone/iPad users see expandable Share → Add to Home Screen instructions.
  All new visible copy is in the existing `tr`, `en`, and `es` catalogs.
- Installation starts on the localized home page. Existing guest/resume behavior
  continues within the browser's storage context; no guest data is transferred
  between different browsers or device installation contexts.

HTTPS is required on the deployed origin; localhost/loopback can be used for
development. Browser/OS installation UI varies. See
[MDN: Making PWAs installable](https://developer.mozilla.org/en-US/docs/Web/Progressive_web_apps/Guides/Making_PWAs_installable)
for installation requirements and
[WebKit: safe areas](https://webkit.org/blog/7929/designing-websites-for-iphone-x/)
for the default viewport behavior.

No service worker, offline shell, background sync, notification permission, or
client game cache is introduced. Current installation requirements do not require
a service worker. Rooms, chat, voice, uploads, and accepted puzzle state continue
to use the live server; this work does not implement offline play.

## Verification — 27 October 2026

Local production build and browser checks used Node 24.22.1 and
`http://127.0.0.1:3067`:

- `npm run build` passed. The existing large-client-chunk warning remains.
- Chromium parsed all three manifests without errors; normal persistent browser
  profiles reported no installability errors through the DevTools protocol.
  Incognito contexts reported `in-incognito`, as expected.
- Manifest MIME type, stable ID, scope, localized launch URLs, referenced PNG
  dimensions, opaque maskable backgrounds, Apple icon, and favicons passed.
- Home pages were checked at desktop 1440 × 1000 and mobile 390 × 844, plus
  320 px width and landscape 844 × 390; no horizontal overflow was observed.
- Turkish, English, and Spanish iOS instructions were opened and checked in a
  touch-enabled Chromium context emulating an iPhone. This is not real Safari
  or physical-device testing.
- Synthetic browser events verified prompt capture across client navigation,
  accepted/dismissed prompts, error feedback, and hiding the control when iOS
  standalone mode is reported. These are control-flow checks, not actual OS
  installation.
- Translated room paths were checked only for their selected manifest, using a
  nonexistent local room code without joining. No room/game/social behavior was
  changed or claimed as regressed by this branding/installation task.
- No page JavaScript errors or service-worker registrations were observed.

Still to verify on physical devices: Android installation and relaunch, iPhone
Share → Add to Home Screen and standalone relaunch, OS splash/icon rendering,
and portrait/landscape safe areas while playing. These checks must use local or
explicitly designated disposable test rooms; this task makes no Puzzle release
or 1,000-player capacity claim.

### Selected-reference revision

The revised artwork was checked against the user's supplied reference and in
the local development browser at `http://127.0.0.1:3000`. The three localized
home pages and a disposable nonexistent room's header were inspected at 1440,
390, and 320 px widths. The logo now shrinks proportionally when room controls
need more space; all checked headers fit without horizontal overflow. No page
JavaScript errors were observed. This was a branding check, not a gameplay run.

The final checks also verified the PNG dimensions, the three ICO sizes,
opaque Apple/maskable icons, foreground placement within the maskable safe
circle, and matching manifest theme colors. The 23-file ZIP was regenerated
from the current assets and checked for integrity and exact source matches.
