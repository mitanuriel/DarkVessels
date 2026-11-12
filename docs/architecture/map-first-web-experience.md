# DarkVessels — Map-First Web Experience

**Status:** Local `UX-02` shell and `UX-03` ownership-filtered order-index implementation/contract evidence complete — browser, visual, and assistive-technology evidence pending
**Tasks:** `UX-01`, `UX-02`, `UX-03`; browser evidence `DEV-10`
**Purpose:** Turn the product owner's map-first visual direction into an accessible, scope-safe interface specification for the existing fixture-first workflow.

**Related documents:** [product specification](../requirements/specs.md) · [security, UI flow, and operations design](security-ui-operations.md) · [technical plan](../requirements/plan.md) · [acceptance catalogue](../testing/acceptance-catalogue.md)

## 1. Design decision and boundaries

The public home route (`/`) becomes a **map-first world overview**, rather than a list of data, orders, or user records. A full-viewport map provides geographic orientation and sets the maritime context. It is not a global catalogue query, an indication that every place may be ordered, or a source of protected information.

The application shell is deliberately quiet: a small brand/status cluster and compact upper-corner navigation sit above the map, while the current workflow appears in a readable panel. The navigation control must be visually subtle, but never literally invisible. It remains a persistent labelled button that is visible on focus and discoverable without hover or a pointer.

This is a presentation and information-architecture refinement. `UX-02` itself did not:

- alter server-side authorisation, organisation isolation, or direct-route enforcement;
- create the later, separately gated fixture-demo registration route, a real payment route, a generic checkout shortcut, or a customer-record browser for operators;
- expose a live-source browser toggle, credentials, Copernicus requests, or provider diagnostics;
- change fixture/lifecycle/result semantics; or
- claim that a browser, accessibility, visual, tile-service, or deployment test has already passed.

The functional workflow remains deliberately bounded:

```text
home map → create fixture-demo account or sign in → new data request
         → selection review/offers → simulated checkout → order status → result map
```

“Purchase” in navigation is therefore named **New data request**. Checkout remains available only after the server has authorised a selection and rediscovered a valid offer.

## 2. Visual direction

The intended visual language is calm, maritime, and professional rather than dashboard-heavy:

| Element | Direction | Constraint |
| --- | --- | --- |
| Map canvas | Full-bleed neutral world map, initially at a global overview (approximately zoom 2). | It must not imply unrestricted/global data acquisition. |
| Shell | Deep navy/blue translucent panels above the map, with enough separation to read safely. | Actual foreground/background combinations still require WCAG AA contrast evaluation before browser acceptance. |
| Primary action | Restrained cyan/teal accent with a text label, for example “Start data request”. | Colour is never the only signal. |
| Fixture/demo state | Persistent text badge such as “Fixture demonstration — simulated data”. | It remains visible on offer, checkout, order, and result states; it cannot be hidden in navigation. |
| Warning/error | Warm amber/red plus plain-language text and an appropriate status role. | No raw provider, credential, or internal diagnostic text is shown. |
| Typography | One clear product title, page heading, readable body text, and concise metadata labels. | Do not shrink essential controls below a practical touch/keyboard target. |

The visual treatment may evolve during implementation, but it must preserve the information hierarchy and semantic constraints in this document. A design token palette is an implementation detail; no unverified contrast claim or pixel-perfect screenshot is acceptance evidence.

## 3. Application shell

### 3.1 Layered composition

On map-oriented routes, the shell uses the map as the main canvas and layers only three stable elements above it:

```text
┌──────────────────────────────────────────────────────────────────────────┐
│ DarkVessels                         [Fixture demonstration] [Menu ≡]     │
│                                                                          │
│                         full-viewport world/map canvas                  │
│                                                                          │
│  ┌──────── workflow panel ────────┐                                    │
│  │ New data request                │                                    │
│  │ Safe step context / form /      │                                    │
│  │ validation / clear next action  │                                    │
│  └─────────────────────────────────┘                                    │
│                                                                          │
│ map attribution and an accessible map-unavailable fallback              │
└──────────────────────────────────────────────────────────────────────────┘
```

The initial public map contains no selection, organisation, order, result, or operator data. It has a concise non-map explanation of the demonstration and visible fixture-demo account/sign-in paths when the separate registration policy is enabled. Map data is contextual only: an authorised selection, offer, order, or result route can add its own bounded AOI/preview/marker layer after its existing server-side access check succeeds.

The page uses dynamic viewport height (`100dvh`) rather than fixed pixel map heights. Panels scroll independently only when necessary; important actions and status remain visible without requiring a hover gesture.

### 3.2 Page blueprints

| Route/state | Map role | Panel content | Primary safe action |
| --- | --- | --- | --- |
| Public home | Global orientation only; no protected or catalogue data. | What the demonstration does, fixture/simulated explanation, a gated demo-account invitation, and sign-in path. | Create demo account or sign in. |
| Fixture-demo registration | No interactive selection required. | Display name, user ID, password/confirmation, clear Buyer-only simulation explanation, and safe validation message. | Create account, then enter New data request. |
| Sign in | Optional quiet geographic backdrop; no interactive selection required. | Existing safe sign-in form and error message. | Sign in. |
| New selection | Interactive bounded AOI map. | Date, collection, clear instructions, validation, and the existing labelled GeoJSON keyboard alternative. | Review request. |
| Selection review/offers | Read-only AOI context. | Dates, collection, safe offer context or clear no-offer state. | Continue only for a valid discovered offer. |
| Simulated checkout | Read-only selected AOI context where useful. | Quote, explicit no-payment/simulated label, confirmation/cancel path. | Confirm simulated order. |
| Orders index | No customer-wide map or cataloguing context. | Only the current Buyer’s own, or Analyst’s same-organisation, safe order summaries. | View an authorised order detail. |
| Order status | Contextual AOI/result state only when authorised. | Persisted safe lifecycle state, timestamps, and next safe status. | View result only when a successful result exists. |
| Result | Read-only preview/marker context only when authorised. | Safe provenance, source/fixture label, marker legend, and no-detection wording. | Return to order or start a new request. |
| Operator route | No customer AOI, preview, order, or result map. | Existing redacted opaque operations detail only. | Return to safe operator/account context. |

The login, no-JavaScript, and map-unavailable states remain proper HTML pages. The visual map cannot become the only way to understand a workflow, make a form submission, or learn why an action is unavailable.

## 4. Navigation and authorisation

### 4.1 Compact menu behaviour

The upper-corner control is a native button with a visible text alternative such as “Open navigation”. Its implementation must:

- have an apparent focus indicator and a minimum practical target size (at least 44 by 44 CSS pixels);
- expose `aria-expanded` and `aria-controls` for the disclosure navigation;
- use semantic `<header>`, `<nav>`, and list/link structure rather than a click-only icon;
- open without hover, close through an explicit close control and `Escape`, and return focus to the trigger after close;
- avoid a keyboard trap: users can close it predictably and continue through ordinary page content; and
- remain usable on touch screens, zoomed text, and reduced-motion preferences.

The menu is a convenience layer, never the security boundary. Its links are server-rendered from the trusted session where possible, and every target still applies the existing server-side authentication, role, ownership, antiforgery, and resource checks.

### 4.2 Navigation matrix

| Session state | Visible navigation | Explicit restriction |
| --- | --- | --- |
| Visitor | Home, concise demonstration information, Create demo account and Sign in only when fixture-demo registration is enabled. | No selection, checkout, order, result, or operations link; the registration form cannot select a role or existing organisation, and protected direct URLs still challenge safely. |
| Buyer | Home, New data request, My orders; Sign out only after its route exists. | Never show another buyer's records; no generic checkout link. |
| Maritime analyst | Home, New data request, Organisation orders; Sign out only after its route exists. | Only same-organisation customer records; no operator functions. |
| Platform operator | Home; account/sign-out or any safe operational entry only after its route exists. | No customer selection/order/result browser, AOI, preview, or broadly enumerated operator records. |

The protected `/orders` index is the only list route for customer orders. It projects safe summary fields after applying Buyer-own or Analyst-same-organisation filtering in the server-side query; it is not a generic record browser. The “My orders” and “Organisation orders” controls therefore appear only for their corresponding roles, while Platform Operator remains excluded from both the route and navigation.

The current shell deliberately renders only implemented routes: when the separate fixture-demo policy is enabled, Visitor sees Home, Create demo account, and Sign in; Buyer sees Home, New data request, and My orders; Maritime Analyst sees Home, New data request, and Organisation orders; Platform Operator sees Home. No sign-out or account page is currently implemented, so this slice does not invent one. Every omitted link remains an unmodified server-side authorisation decision, not a client-side restriction.

## 5. Responsive and accessible behaviour

| Viewport | Map | Workflow panel | Navigation |
| --- | --- | --- | --- |
| Desktop (about 1024px and wider) | Occupies the entire viewport behind the shell. | Fixed-width side sheet with a readable maximum width; map remains visible. | Upper-corner disclosure menu. |
| Tablet | Retains map context with a narrower side or bottom panel according to available width. | Does not cover every action or map attribution. | Same labelled control; links remain touch-sized. |
| Compact/mobile | Retains a useful map region where appropriate. | Full-width bottom sheet/stacked panel with stable headings, visible close/back actions, and normal document scrolling. | Same control; no hover-only interaction or tiny icon-only critical action. |

All viewport variants must retain:

1. a skip link to the main workflow content;
2. logical heading order and landmarks;
3. visible focus, readable status text, and meaningful labels that do not depend on colour or position;
4. the existing labelled GeoJSON field as the non-pointer way to define an AOI;
5. a static server-rendered description/validation path when JavaScript is unavailable; and
6. a readable map/tile-unavailable message when the basemap or client script cannot load.

Only lifecycle/validation changes that matter to the user should use a polite live region. The interface must not announce every map movement or decorate arbitrary text as an alert.

## 6. Basemap, fixture, and no-network policy

The full-world landing map is a presentation surface. It may use the existing configured Leaflet basemap with its required attribution, but neither it nor the menu may call Copernicus, load customer data, or enable live mode in the browser.

Browser tests must run against the local fixture stack and must not depend on a public tile provider. The later test harness will stub, block, or otherwise provide a deterministic tile/map fallback, while asserting stable semantic labels, map data, focus behaviour, and safe text states rather than pixel comparisons. Existing Node client-script tests remain useful contract coverage but are not browser, visual, keyboard, screen-reader, or tile-service proof.

## 7. Acceptance and delivery sequence

The following scenarios now have partial local contract evidence; fixture-browser proof remains planned:

| Scenario | Intended proof | Evidence layer |
| --- | --- | --- |
| `AT-UX-01` | Public home is a full-viewport, global map-first shell with no protected data and a meaningful non-map fallback. | Implemented default-markup contract; fixture browser pending. |
| `AT-UX-02` | The compact menu is keyboard/screen-reader discoverable, closes predictably, and displays only the current role's permitted entry points; direct routes remain server-protected. | Implemented authorisation/markup and Node disclosure contract; fixture browser pending. |
| `AT-ORD-01` | Buyer and Analyst receive only scoped, safe order summaries; Visitor and Operator have no index access. | Implemented Web contract and PostGIS visibility query; fixture browser pending. |
| `AT-UX-03` | Selection remains usable through labelled HTML/GeoJSON controls when pointer interaction, tiles, or JavaScript are unavailable. | Web contract and fixture browser. |
| `AT-UX-04` | Desktop and compact layouts preserve a visible primary action, readable status, and usable navigation without a focus trap. | Fixture browser at controlled viewport sizes. |

`UX-01` is a completed specification task. `UX-02` now provides a shared Razor layout, responsive stylesheet, public full-viewport map shell, fixture badge, role-safe compact menu, no-JavaScript navigation, and layout sections for the existing map pages without changing product data rules. Its local tests cover public-data omission, rendered role links, disclosure/Escape/focus behaviour, and safe client map fallbacks. `UX-03` adds the separately tested Buyer-own/Analyst-same-organisation order index and makes the corresponding menu links real without creating an Operator customer browser. Browser execution, controlled viewport review, keyboard/screen-reader sessions, contrast evaluation, tile-service behaviour, and visual evidence remain part of `DEV-10`; no browser framework or external map dependency has been added as evidence.
