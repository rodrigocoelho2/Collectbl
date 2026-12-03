# First look

The design Collectbl was built from, made in Claude Design (Dec 2026).

| File | What it is |
| --- | --- |
| `Main.dc.html` | Home on the computer: the collection's value with its chart and ranges, the numbers (items, complete in box, gain on paid, wishlist), the value by platform, the most valuable items and the shelf. |
| `Item.dc.html` | An item: the cover, what it's worth, what was paid and the gain, the price guide (loose, complete in box, new, graded) with its history, what's in the box, the copy's details and the recent sales. |
| `Phone.dc.html` | Home on the phone: the value, scan / search / add by hand, recently added, the most valuable, and the dock. |
| `canvas.json` | How the three artboards sit on the canvas. |

They're Claude Design artboards (templated HTML with `{{…}}` values and `sc-if` / `sc-for` blocks), so they open in
Claude Design rather than straight in a browser. The working pages are `Collectbl.Website/Views/Home/Index.cshtml`,
`Views/Items/Index.cshtml` and the phone layout in `wwwroot/css/app.css`. (The graded price and the photos of your copy
are in the mock but not in the app yet.)
