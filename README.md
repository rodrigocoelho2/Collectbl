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

> The prices are what eBay listings **ask** (not what things sold for), worked out by Collectbl from their titles: a
> guide, not an appraisal. Your own value on an item always wins. Game data and covers come from
> [IGDB](https://www.igdb.com) (Twitch); Collectbl keeps only the image ids. (*Collectbl* is a collectible that lost
> an i somewhere behind the sofa.)

---

## Features

**Home**

- **What your collection is worth**, in one big number that counts up, and how it moved: the change in euros and in %
  over the range you pick (**1M, 3M, 1Y, 5Y, All**), with a chart that redraws in place. A point is kept every day.
- **Four numbers**: items (games, consoles, the rest), games **complete in box**, the **gain on what you paid** (only
  over the items whose price you gave) and the wishlist, with how many are already at or under your alert price.
- **By platform**: what each console's games and hardware are worth, as bars in the platform's own colour. Tap one for
  its shelf.
- **Most valuable**: the top five, with how their price moved in the last 30 days (▲ 12%). Then **Recently added**.

**The shelf**

- **Covers in the platform's colour**, with a spine down the side and a badge for how complete each copy is: **LOOSE,
  BOXED, CIB, SEALED**. Games stand like boxes, handheld cartridges are squarer, consoles lie like their boxes.
- **Games, consoles, accessories** as tabs with their counts, **a platform filter** (only the ones you have), six
  orders (value, name, recently added, platform, gain, year), and a **search** from the top bar that looks in names,
  platforms, editions and where things are kept.
- **A list view**: the platform, the copy, what you paid, what it's worth and the gain, in columns.

**An item**

- **Your copy is worth / you paid / the gain**, in euros and in %.
- **The price guide**: loose, complete in box and new/sealed, each with how many listings it's from. Tap one to see its
  **history** of the last year. "Checked 2 h ago", and a **Check eBay now** button.
- **What you have**: tap the cartridge (or disc, game card, console), the box, the manual, the inserts, "still
  sealed", and the value follows at once (loose, boxed, complete in box, sealed).
- **Your copy**: condition, region, where it is, where you bought it and when, notes. **Edit** opens everything in a
  dialog; **Remove** asks first.
- **The listings it's from**, with links to eBay, and the words that were searched. **Other words** fixes the price of
  a game whose PAL name is different (*Pokémon Amarillo*) or whose title confuses the search.
- On the wishlist: **your alert price**, how far the listings are from it, and **Got it!**, which moves it to the shelf
  with what you paid and today's date.

**Adding things**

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
  the Home Screen like an app. A bright, blocky look (colour tiles, foil cards) in Unbounded, Inter and JetBrains Mono, with **eight colours**
  (Amber, Mint, Coral, Iris, Sky, Lime, Rose, Ember) in Settings that follow your account to every device.
- **Works without the keys too**: without IGDB, games are added by name; without eBay, the values you type count.

**Fluid on purpose**

- Covers **fly between pages**: tap one on the shelf and it becomes the item page's cover (View Transitions).
- Covers **fade in sharp** over their colour; the value **counts up**; the bars grow; things arrive in a quick cascade.
  With "reduce motion" on, nothing moves.
- A link to the page you're already on doesn't reload it: it just scrolls back to the top.

## Screenshots

### On the phone
<img src="docs/images/everyday.png" alt="Phone: home, the shelf, an item and adding a game">

### On the computer
<table>
<tr>
<td width="50%"><b>The shelf</b><br><img src="docs/images/desktop-collection.png" alt="The shelf: covers in the platforms' colours with LOOSE, CIB and SEALED badges"></td>
<td width="50%"><b>An item</b><br><img src="docs/images/desktop-item.png" alt="An item: what it's worth, the price guide with its history, the parts and the listings"></td>
</tr>
<tr>
<td width="50%"><b>List view</b><br><img src="docs/images/desktop-list.png" alt="The shelf as a list: platform, copy, paid, worth and gain"></td>
<td width="50%"><b>Wishlist</b><br><img src="docs/images/desktop-wishlist.png" alt="The wishlist"></td>
</tr>
<tr>
<td width="50%"><b>Adding a game</b><br><img src="docs/images/desktop-add.png" alt="Add: search the catalog, pick the platform, or a console from the grid"></td>
<td width="50%"><b>The form</b><br><img src="docs/images/desktop-new.png" alt="The item form: platform, region, shelf or wishlist, what's in the box, the details"></td>
</tr>
</table>

<details>
<summary>Settings</summary>
<img src="docs/images/desktop-settings.png" alt="Settings: colours, the price guide, the catalog, password and accounts">
</details>

The pictures use sample data. Without covers, items are drawn in their platform's colour with their name; with IGDB
they're the real covers.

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
sudo bash /volume1/docker/_scripts/apps/apps.sh atualizar collectbl
```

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
  come in their case). A box without the manual doesn't count.
- The outliers go (anything under a third or over three times the middle, then beyond 1.5× the spread of the middle
  half), and each price is the **median** of at least two listings. Up to 30 of them are kept and shown on the item.
- A **boxed** copy without its manual is worth halfway between loose and complete; a copy that's only the box or the
  manual gets no price. Your own value on an item always wins.
- Every product someone owns or wants is checked **once a day from 05:00** (one call per site; the free limit is
  5,000 a day), when it's added, and when you press **Check eBay now**. Each check is a point of its price history, and
  every collection's value is kept for the day after it.
- **Asking prices**, not sales: eBay's sold listings aren't in the free API, so the guide usually sits a little over
  what things sell for. A game whose title in Spain is different gets better prices with **Other words** on its page.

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
Collectbl.WebApi     the engine: accounts, the catalog (IGDB), items and products, the price guide (eBay), the daily job
Collectbl.Sdk        typed client of the WebApi (the Website's only way in)
Collectbl.Website    the app: ASP.NET Core MVC, Razor views, one stylesheet and one script, a PWA
Collectbl.UnitTest   the price guide (titles, tiers, medians), values, product keys, platforms, IGDB, typed prices, the SDK contract
```

- Every database call is a stored procedure through Dapper; no SQL in C#.
- The Website never references the WebApi: `Collectbl.Sdk` carries copies of the DTOs, and a test checks they match.
- The rules that decide a price are plain functions (`PriceEstimator`, `ListingText`, `Copies`) with their own tests;
  eBay and IGDB are only called from `EbayClient` and `IgdbCatalog`.
- Builds and checks happen on the NAS (`apps.sh atualizar collectbl`); there is no GitHub Actions workflow.
- Locally: copy the two `appsettings.Development.json.example` files to `appsettings.Development.json`, point the
  WebApi at a SQL Server, and run both projects (`Collectbl.WebApi` on :5103, `Collectbl.Website` on :5102).
- The design mock the app was built from is in [docs/mockups/first-look](docs/mockups/first-look).

---

<p align="center"><sub>Collectbl isn't affiliated with eBay, IGDB, Twitch, Nintendo, Sony, Microsoft, Sega or Atari. Platform names are their owners' trademarks.</sub></p>
