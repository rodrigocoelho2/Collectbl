<p align="center">
  <img src="docs/images/banner.png" alt="Collectbl — Every cartridge, disc and console. And what it's worth." width="100%">
</p>

<p align="center">
  A <b>self-hosted</b> shelf for the games and consoles you own: every cartridge, disc and console, loose, boxed or
  sealed, what each one is worth from a <b>price guide built from eBay listings</b> and checked every morning, and how
  the whole collection's value moves. On the phone and on the computer, on your own server.
</p>

<p align="center">
  <img alt=".NET 10" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="ASP.NET Core" src="https://img.shields.io/badge/ASP.NET%20Core-WebApi%20%2B%20MVC-5C2D91">
  <img alt="SQL Server" src="https://img.shields.io/badge/SQL%20Server-Dapper%20%2B%20stored%20procedures-CC2927?logo=microsoftsqlserver&logoColor=white">
  <img alt="IGDB" src="https://img.shields.io/badge/IGDB-games%20%C2%B7%20covers-9147FF?logo=twitch&logoColor=white">
  <img alt="eBay" src="https://img.shields.io/badge/eBay-Browse%20API%20%C2%B7%20price%20guide-E53238?logo=ebay&logoColor=white">
  <img alt="Docker" src="https://img.shields.io/badge/Docker-UGREEN%20NAS-2496ED?logo=docker&logoColor=white">
  <img alt="PWA" src="https://img.shields.io/badge/PWA-phone%20%2B%20computer-F2B84B">
</p>

<p align="center">
  <a href="#features">Features</a> ·
  <a href="#screenshots">Screenshots</a> ·
  <a href="#deploying-on-the-nas">Deploying on the NAS</a> ·
  <a href="#the-price-guide-ebay">The price guide</a> ·
  <a href="#the-game-catalog-igdb">IGDB</a> ·
  <a href="#sign-in-with-discord">Discord</a> ·
  <a href="#development">Development</a>
</p>

<p align="center">
  <img src="docs/images/hero.png" alt="Collectbl: home on the computer and on the phone" width="100%">
</p>

> The prices come from eBay listings, worked out by Collectbl from their titles: a guide, not an appraisal. eBay doesn't
> share what things really sold for, so a listing that disappears counts as **probably sold** and weighs the most. Your
> own value always wins. Game data and covers come from [IGDB](https://www.igdb.com) (Twitch); Collectbl keeps only the
> image ids. (*Collectbl* is a collectible that lost an i somewhere behind the sofa.)

---

## Features

**Home**

- **One piece in the light**, in 3D, and the whole page in its colour (read from its cover). Swipe through the collection;
  the piece turns with your finger. Tap it for a closer look.
- **What it's all worth**, in digits that roll, and a horizon line behind the piece: how the value moved over **1M, 3M,
  1Y, 5Y, All**. A point is kept every day.
- On the computer, the piece's price, listing by listing, sits next to it, and every spine you own stands along the
  bottom: click one and it takes the light.

**The shelf**

- **Spines on boards**, one board a platform, each in its cover's colour. The first tap pulls one out (its name and value
  show above), the second opens it. Typing dims the rest.
- Or as **covers**, or as a **list** with what you paid, what it's worth and the gain. Games, consoles and accessories,
  by platform, in six orders. The **wishlist** is one tap away.

**A piece, close up**

- **Turn it, open its box**: every platform has its own form. A Game Boy cartridge has its notch, the N64's its round
  shoulders, a Switch card is small and tall, a PSP disc sits in its shell; and the boxes too, from the N64's wide cardboard
  to a PS3 case, with a lid that opens, the manual and what's inside. What's missing is a dashed outline.
- **A price you can understand**: every listing is a dot. Tap one that isn't the same thing, say **Not mine**, and the
  price moves there and then. The band is where most of them are; **Solid, Fair** or **Thin** says how much to trust it.
- **Left out automatically**: the copies, lots, empty boxes, other regions and odd prices that don't count, each with its
  reason, and a button to count one after all.
- **What you have**: tap the cartridge, the box, the manual, the inserts, "sealed", and the piece and its value follow.
  It also says what finding the missing parts would add.
- Your copy's details, **Check eBay now**, and **other search words** for a game sold under another name (*Pokémon Amarillo*).

**Sets**

- Once you have a game of a series Collectbl knows (29 sets: Pokémon, Zelda, Mario, Metroid, Final Fantasy, Crash…), its
  set shows up: what you have, what's missing, and **what finishing it costs**. Tap a missing one to put it on the wishlist.

**Check**

- Collectbl asks only when it isn't sure: a card a listing, **swiped left (not mine) or right (mine)**, the ones that
  change a value the most first (one that would hardly move it isn't asked). It remembers, also when the same thing is listed again.
- Below, the values worth a second look: no price, few listings, or far from the rest.

**Adding things**

- **A photo of a shelf**: Gemini reads the names, and you get the list to confirm, with the ones you already have unticked.
- **In a shop**: find what you're holding, slide to what they're asking, and it says *Take it*, *Fair price* or *Leave
  it*, whether you already have it, and which set it would help finish.
- **Search the whole IGDB catalog as you type** (only games on the platforms Collectbl knows, the physical ones), with
  skeleton rows while it looks; each result shows **the platforms it came out on**: tap the one you have.
- **Scan the barcode** with the phone's camera (where the browser can read barcodes) or type its digits: Collectbl looks
  it up on eBay and searches the catalog with the name it finds.
- **Consoles** from a grid of every platform, with their colour or edition (*Atomic Purple*, *Pikachu edition*);
  **accessories and anything else** by name.
- **Import a list**: paste one thing a line (`game | Pokémon Crystal | gbc | pal | cartridge | mint | 90 | 2026-10`),
  check it (every game is looked up in the catalog, with a picker when the name isn't the same) and add it all at once.
- **Find covers**: every game without a cover (added by hand, or when IGDB was busy), looked up again by its name and
  platform, to pick the right one and fix them all at once.
- **Not in the catalog?** Add it by hand: a name and a platform are enough.
- **One form for everything**: the platform, the region (PAL, NTSC-U, NTSC-J), shelf or wishlist, what's in the box,
  what you paid (type it any way: `9,80`, `9.80`, `€ 95`, `1.234,50`), when and where, the condition, where it's kept,
  your own value, notes. A new item gets its price there and then.

**Built to self-host**

- **No SQL Server of its own**: it uses the **shared SQL Server** already on the NAS (`shared-sql`, network `sql-net`)
  with **its own login** (`collectbl`) that can only open the Collectbl database. The one-shot **database deploy**
  creates the database and that login as sa, and brings both up to date on every update.
- **Products are shared**: two people in the house with the same game share its price guide and its history; each has
  their own copy, with its own parts, price paid and notes.
- **Sign in with Discord**: link it to an existing account in Settings (the password keeps working), or sign up with it.
- **Accounts for the house**: the first account (protected by a setup key) is the admin and can remove accounts.
  Sign-ups can be closed.
- **Phone and computer**: the same pages, a dock with a big **+** on the phone and a top bar on the computer; adds to
  the Home Screen like an app. Funnel Display and Funnel Sans, white on the colour of the piece; **eight
  colours** in Settings for the pages without one.
- **Works without the keys too**: without IGDB, games are added by name; without eBay, the values you type count; without
  Gemini, there are no photos.

**Fluid on purpose**

- Pieces **fly between pages** (View Transitions), covers fade in sharp, digits roll, the line redraws, boxes open. With
  "reduce motion" on, nothing moves.
- A link to the page you're already on doesn't reload it: it just scrolls back to the top.

## Screenshots

### On the phone
<img src="docs/images/everyday.png" alt="Phone: home, the shelf, an item and adding a game">

### On the computer
<table>
<tr>
<td width="50%"><b>The shelf</b><br><img src="docs/images/desktop-collection.png" alt="The shelf: spines on boards, one board a platform"></td>
<td width="50%"><b>A piece, close up</b><br><img src="docs/images/desktop-item.png" alt="A cartridge with its missing box as a dashed outline, and its price as dots"></td>
</tr>
<tr>
<td width="50%"><b>Sets</b><br><img src="docs/images/desktop-sets.png" alt="Sets: what's there, what's missing and what it costs"></td>
<td width="50%"><b>Check</b><br><img src="docs/images/desktop-check.png" alt="Check: a card with a listing, mine or not mine"></td>
</tr>
<tr>
<td width="50%"><b>In a shop</b><br><img src="docs/images/desktop-shop.png" alt="In a shop: the price they're asking against what it goes for"></td>
<td width="50%"><b>List view</b><br><img src="docs/images/desktop-list.png" alt="The shelf as a list: platform, copy, paid, worth and gain"></td>
</tr>
</table>

<details>
<summary>Settings</summary>
<img src="docs/images/desktop-settings.png" alt="Settings: colours, the price guide, the catalog, password and accounts">
</details>

The pictures use sample data and made-up covers; with IGDB they're the real ones. Without a cover, a piece has its
platform's colour and its name.

## Deploying on the NAS

Collectbl joins the other apps on Prometheus: its own folder next to them, the **shared SQL Server** and a **Portainer
stack** managed by `apps.sh`. Run these over SSH.

**The quick way**: clone it next to the other apps and run the setup script. It writes the `.env` (the sa password
from `shared-sql`, new random keys, and the IGDB and Discord credentials from Ludex's `.env` when it's there), builds on the NAS,
adds Collectbl to `apps.py`, creates the Portainer stack, checks the database and the `collectbl` login (and that it
can't open the other apps' databases), and adds a Collectbl card to Homepage.

```bash
cd /volume1/docker/apps
git clone https://github.com/rodrigocoelho2/Collectbl.git Collectbl
sudo bash Collectbl/deploy/prometheus-setup.sh
```

The script finds the folders from where the clone is, so it works under `/volume1` or `/volume3`. Then put the eBay
keys in `.env` (see [the price guide](#the-price-guide-ebay)) and update.

**By hand**

1. **Get the code and fill in `.env`**

   ```bash
   cd /volume1/docker/apps
   git clone https://github.com/rodrigocoelho2/Collectbl.git Collectbl
   cd Collectbl
   cp .env.example .env
   nano .env
   ```

   - `SQL_SA_PASSWORD`: the same as in `shared-sql/.env`.
   - `SQL_APP_PASSWORD`: a new password for the `collectbl` login (letters and numbers; `.env.example` has a
     one-liner that makes one). Keep it in Vaultwarden. You don't create the login: db-deploy does.
   - `COLLECTBL_API_KEY`, `COLLECTBL_SETUP_KEY`: two more random strings.
   - `IGDB_CLIENT_ID`, `IGDB_CLIENT_SECRET`: see [the game catalog](#the-game-catalog-igdb).
   - `EBAY_CLIENT_ID`, `EBAY_CLIENT_SECRET`: see [the price guide](#the-price-guide-ebay).

2. **Build it, and make the volume for the sign-in keys**

   ```bash
   sudo docker compose build
   sudo docker volume create collectbl_keys
   ```

3. **Add it to `apps.py` and create the stack**

   In `/volume1/docker/_scripts/apps/apps.py`, add one line to `APPS`:

   ```python
       "collectbl":  ("Collectbl",  "collectbl"),
   ```

   then:

   ```bash
   sudo bash /volume1/docker/_scripts/apps/apps.sh migrar collectbl
   ```

   The stack comes up in Portainer: `collectbl-db-deploy` runs once and exits (database and login), then
   `collectbl-webapi` and `collectbl-website`. Open `http://<nas-ip>:5102` and create the first account with the setup
   key.

4. **Reach it from outside** (optional): in Nginx Proxy Manager, a proxy host `collectbl.prometheus-nas.com` →
   `collectbl-website`, port `8080` (the website is on `nas-net`). The barcode scanner needs HTTPS (the phone only
   opens its camera for secure pages).

**Updating** after a push to `main`:

```bash
sudo bash /volume1/docker/_scripts/apps/apps.sh atualizar collectbl   # on the NAS
sudo bash /opt/docker/stacks/atualizar-app.sh collectbl                # on Atlas
```

On Atlas the stack has its own compose and `stack.env` in `/opt/docker/stacks/collectbl`: a new setting goes there too.

It pulls, builds on the NAS, redeploys the stack (db-deploy applies any schema change) and cleans old images. If the
build fails, the running version stays.

### Anywhere else

`docker-compose.yml` expects a SQL Server called `shared-sql` on a Docker network called `sql-net`. With your own SQL
Server, set `SQL_SERVER` in `.env` to its container name (on `sql-net`) and run
`docker network create nas-net && docker compose up -d --build`.

## The price guide (eBay)

The price guide reads **eBay's Browse API**, which is free with an eBay developer keyset:

1. Join the [eBay Developers Program](https://developer.ebay.com/signin) (free; the account is approved in about a day).
2. In **Application Keys**, create a **Production** keyset. eBay asks about *marketplace account deletion
   notifications*: opt out (Collectbl reads public listings only and keeps no eBay user data), or the keyset stays
   disabled.
3. Copy the **App ID (Client ID)** and the **Cert ID (Client Secret)** into `.env` as `EBAY_CLIENT_ID` and
   `EBAY_CLIENT_SECRET`, and update Collectbl. Settings says "On".

**How a price is worked out**

- Collectbl searches eBay for the product's name and how listings name its platform (`pokemon yellow (game boy,
  gameboy, gb)`), in the video games or consoles category, on every site in `EBAY_MARKETPLACES` (`EBAY_ES,EBAY_IE` by
  default: Spanish listings, and Irish and UK ones in English, all in euros), fixed-price listings only.
- It keeps the listings that **are** the product: the right platform (a Game Boy Color listing isn't a Game Boy one),
  the right region (PAL / NTSC-U / NTSC-J), no sequel the name doesn't have (*Super Mario Land 2* isn't *Super Mario
  Land*), and none of reproductions, lots, bundles, empty boxes, manuals only, parts or broken ones. Of those, the ones
  that name it best.
- Each listing counts for **loose, complete in box or sealed** by what its title says, in Spanish, English, German,
  French, Italian or Portuguese ("solo cartucho", "CIB", "completo caja y manual", "OVP mit Anleitung", "precintado"…).
  A title that says nothing counts as loose for cartridges and consoles, and as complete for discs and cards (they
  come in their case). A box without the manual doesn't count. Anything sold as **new** counts for the
  sealed price only, so new consoles don't raise the price of a used one.
- **Every listing it looked at is kept, with what it did with it**: counted, left out (and why), or not sure. An odd price or
  a "+ something" in the title is *not sure*: it doesn't count until you answer in **Check**. Far off (over four times the
  middle, or under a quarter), it's left out.
- **What you say wins**: *Not mine* and *It's the same* stay with the listing, and with the same title listed again.
- **Probable sales**: when a listing that counted is no longer in the results, eBay is asked about it; if it ended, it was
  probably sold. For 90 days it weighs three times one that's still for sale, and one nobody bought in 60 days weighs half.
  Each price is the **weighted median** of at least two listings. It starts as asking prices and gets better as weeks pass.
- A **boxed** copy without its manual is worth halfway between loose and complete; a copy that's only the box or the
  manual gets no price. Your own value on an item always wins.
- Every product someone owns or wants is checked **once a day from 05:00** (one call per site; the free limit is
  5,000 a day), when it's added, and when you press **Check eBay now**. Each check is a point of its price history, and
  every collection's value is kept for the day after it.
- eBay's real sales aren't in the free API (they need an approved partner account), so this is an approximation. A game
  whose title in Spain is different gets better prices with **Other words** on its page.
- The missing games of your sets are looked up when you open **Sets**, about once a week each.

## Photos of a shelf (Gemini)

Optional: put a [Gemini API key](https://aistudio.google.com/apikey) in `.env` as `COLLECTBL_AI_API_KEY`. The one Kardia
uses works; on Atlas this copies it (without printing it) into Collectbl's stack:

```bash
sudo bash /opt/docker/apps/Collectbl/deploy/gemini-from-kardia.sh
```

Gemini is often overloaded (503): each model in `COLLECTBL_AI_MODELS` is tried twice, then the next one is asked. If all
are busy, the photo stays on the page and **Try the same photo again** sends it. The photo is made smaller on the phone,
goes to Google to be read, and isn't kept by Collectbl.

## The game catalog (IGDB)

IGDB is free and is used through a Twitch application (the one Ludex uses works too):

1. Sign in at [dev.twitch.tv/console/apps](https://dev.twitch.tv/console/apps) (any Twitch account, with two-factor
   authentication on) and **Register Your Application**: any name, OAuth Redirect URL `http://localhost`, category
   *Application Integration*, client type *Confidential*.
2. **Manage** → copy the **Client ID**, press **New Secret** and copy the **Client Secret**.
3. Put them in `.env` as `IGDB_CLIENT_ID` and `IGDB_CLIENT_SECRET`, and update Collectbl.

Collectbl trades them for an app token (renewed on its own) and searches IGDB as you type, keeping to the platforms it
knows. The name, the cover and the year are copied into the product when you add it.

## Sign in with Discord

Optional:

1. At [discord.com/developers/applications](https://discord.com/developers/applications) make an application (one is
   enough for all your apps). In **OAuth2**, copy the **Client ID**, **Reset Secret** and copy the **Client Secret**,
   and under **Redirects** add `https://<where you open Collectbl>/signin-discord` (one per address).
2. Put them in `.env` as `DISCORD_CLIENT_ID` and `DISCORD_CLIENT_SECRET`, and update Collectbl.
3. Already have an account? Sign in with your password, open **Settings → Discord → Link Discord**. From then on
   **Sign in with Discord** opens that same account, with everything in it.
4. Someone new presses **Sign in with Discord** (or **Sign up with Discord**), picks a user name, and has an account
   with no password. They can add one in Settings; until then Discord can't be unlinked, so nobody gets locked out.

Collectbl only asks Discord who you are (the `identify` scope). New accounts through Discord follow
`COLLECTBL_ALLOW_REGISTRATION`: with it off, a Discord account that isn't linked can't sign in and doesn't create one.

## Development

```
Collectbl.Database   SQL Server project: tables, stored procedures, and the app login (post-deploy) → dacpac
Collectbl.Library    shared enums, the platforms, how complete a copy is and what it's worth, ServiceApiResponse
Collectbl.WebApi     the engine: accounts, the catalog (IGDB), items, sets, deals, photos (Gemini), the price guide (eBay), the daily job
Collectbl.Sdk        typed client of the WebApi (the Website's only way in)
Collectbl.Website    the app: ASP.NET Core MVC, Razor views, one stylesheet and one script, a PWA
Collectbl.UnitTest   the price guide (titles, tiers, medians), values, product keys, platforms, IGDB, typed prices, the SDK contract
```

- Every database call is a stored procedure through Dapper; no SQL in C#.
- The Website never references the WebApi: `Collectbl.Sdk` carries copies of the DTOs, and a test checks they match.
- The rules that decide a price are plain functions (`PriceEstimator`, `ListingText`, `Copies`) with their own tests;
  eBay, IGDB and Gemini are only called from `EbayClient`, `IgdbCatalog` and `GeminiClient`.
- Builds and checks happen on the NAS (`apps.sh atualizar collectbl`); there is no GitHub Actions workflow.
- Locally: copy the two `appsettings.Development.json.example` files to `appsettings.Development.json`, point the
  WebApi at a SQL Server, and run both projects (`Collectbl.WebApi` on :5103, `Collectbl.Website` on :5102).
- The design mock the app was built from is in [docs/mockups/first-look](docs/mockups/first-look).

---

<p align="center"><sub>Collectbl isn't affiliated with eBay, IGDB, Twitch, Nintendo, Sony, Microsoft, Sega or Atari. Platform names are their owners' trademarks.</sub></p>
