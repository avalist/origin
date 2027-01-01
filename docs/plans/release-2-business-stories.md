# Release 2 campaign stories

**Status:** approved and published on 2027-01-01 in `avalist/origin`. Each heading names its issue. The [spec registry](../specs/_index.yaml) holds the confirmed prerequisites and slices. Nothing is built yet.

Sources: [Product 0.7 §§5 and 9](../PRODUCT.md) (MKT-R01 to MKT-R11), PD-09, PD-15, PD-16 and PD-22 in the [core rules](../core-rules.md) and [BRD 1.3](../BRD.md), and [Architecture 0.6 §6.1](../ARCHITECTURE.md). Every item starts at source revision 1. TF-25, US-064 to US-067 and US-070 are at revision 2 since 2027-01-01, when campaigns began to share their places by turns instead of reserving days.

## Shared rules

- Work uses synthetic data, and campaigns stay off in real use until gate L3-M is passed and the activity is approved.
- No price, payment, membership or billing status exists yet. Nothing promises views, clicks or sales.
- A campaign never changes the order of normal lists, search or `/new-releases`. Each place shows the label สปอนเซอร์.
- All days are calendar days in Bangkok. A campaign starts tomorrow at the earliest. Except for a season, it ends at most 60 days ahead.
- Nothing is reserved and no day is ever full. Approved campaigns of the same place and day share it: each time the page is opened, a brand is picked at random, then one of its campaigns. Nobody is promised how often a campaign is shown.
- A brand has at most 3 campaigns that wait for a decision or are approved and not over.

| Type | What the owner chooses | Days | Campaigns that share a place |
| --- | --- | --- | --- |
| Product Launch | One product and a start day | 7 | Launches that start on the same day |
| Featured Product | One product | 7 or 14 | Products of the same taste |
| Brand Spotlight | A text, one image of the published storefront, and 1 or 2 products | 7 or 14 | All spotlights |
| Seasonal Collection | One product for an open season | Those of the season | Set by the operator for each season |

## US-064 (#154) — Owner Requests a Campaign

As a brand owner, I want to choose products and days for a campaign, so that I can ask to be shown on the home page.

- The owner saves a draft of a Product Launch, Featured Product or Brand Spotlight, changes it, deletes it, and sends it for approval.
- Only published products of the owner's brand that can be shown now can be chosen. This is checked again when the request is sent.
- The form shows how many approved campaigns already share the chosen days, and says that how often a campaign is shown is not promised.
- A request cannot be sent while the brand has 3 campaigns that wait or are approved and not over. Returned, refused, cancelled and ended ones do not count.
- Staff cannot see or send requests. Another brand's request looks the same as an unknown one.

**Out of scope:** seasonal requests (US-070), staff access, prices, new image uploads.
**Prerequisites:** TF-25, US-020 (#20), US-023 (#23).

## US-065 (#155) — Operator Decides on a Campaign Request

As an operator, I want to check every request before it appears, so that no unchecked promotion reaches visitors.

- The operator sees the waiting requests, oldest first, and a preview of what visitors will see.
- The operator approves, returns for correction with a reason, or refuses with a reason. The owner sees the decision and reason in the portal and gets an email.
- The operator sees how many approved campaigns share the same place and days. If the brand or product can no longer be shown, nothing is approved, and the operator sees why.
- Of two decisions at the same moment, only the first counts.
- The decision applies to exactly the content that the operator saw. Who decided, when and why is in the audit records.

**Out of scope:** automatic approval, waiting lists, changing the owner's content.
**Prerequisites:** US-064, TF-13 (#76).

## US-066 (#156) — Owner Corrects or Cancels a Campaign

As a brand owner, I want to correct or cancel my campaign, so that it stays right when my plans change.

- The owner corrects a returned request and sends it again. The earlier reason stays visible.
- The owner can take back a request that waits, to change it.
- Changing an approved campaign before it starts means taking it back, which ends its approval. The portal warns about this first.
- A campaign that has started cannot be changed. It can be cancelled and then disappears at once.
- A cancelled or refused request cannot be opened again.

**Out of scope:** refunds, moving a campaign to other days without a new approval.
**Prerequisites:** US-065.

## US-067 (#157) — Visitor Sees Approved Campaigns on the Home Page

As a visitor, I want promoted products clearly marked, so that I can discover them and know that they are promoted.

- The home page shows approved campaigns of the three types on their days, in the places that exist today. The made-up campaigns are removed.
- Each place picks anew every time the page is opened: a brand at random, then one of its campaigns. A brand with several campaigns is not shown more often.
- A Product Launch stands on its start day on the seven-day stage, with the label, in place of the normal product of that day. That product stays in `/new-releases`.
- A Featured Product appears only beside its own taste. A Brand Spotlight shows the approved text and image.
- An empty place is left out, or shows the normal product on the stage. If campaigns cannot be read, the rest of the page still works.
- The page works without JavaScript.

**Out of scope:** weights, other pages, personal targeting.
**Prerequisites:** US-065, US-029 (#29), US-057 (#57).

## US-068 (#158) — Campaigns Stop When They Must

As an operator, I want campaigns to stop at once when they must, so that visitors never see something that is over or not allowed.

- A campaign disappears when its last day ends, also if background work has failed.
- It disappears at once when the brand or any of its products is hidden, in review, unpublished or inactive.
- It also disappears when a product gets a new published version, until an operator approves the campaign again. A change of price or availability does not count. The owner is warned before publishing.
- The operator can stop a campaign with a reason. Only a new request brings it back. The owner sees the reason and gets an email.
- When the cause of an automatic stop ends, the campaign shows again only within its approved days. Lost days are not added.

**Out of scope:** replacement days and refunds.
**Prerequisites:** US-067, US-032 (#32), US-033 (#33).

## US-069 (#159) — Operator Prepares a Seasonal Collection

As an operator, I want to prepare a collection for a season, so that several brands can take part together.

- The operator sets a name, a text, the first and last day, the last day for requests and the number of products.
- Seasons cannot overlap. A season can be opened for requests, changed and closed.
- After the first approval, the days cannot change and the number of products cannot go below those approved.

**Out of scope:** seasons made by brands, a separate season page.
**Prerequisites:** TF-25.

## US-070 (#160) — Brand Joins a Seasonal Collection

As a brand owner, I want to join a season with a product, so that people looking for gifts can find it.

- The owner sees open seasons and asks to join with one product for each brand and season. It uses the same sending, decision, correction and cancelling as other campaigns.
- The home page shows the season with its approved products and the label. The same rules for stopping apply to each product.
- A season without products is left out.

**Out of scope:** several products of one brand in a season.
**Prerequisites:** US-069, US-066, US-068.

## US-071 (#162) — Owner and Operator See Campaign Results

As a brand owner, I want to see what a campaign did, so that I can decide whether to do it again.

- For each campaign, the owner sees its days, the days on which it was really shown, how often it was shown, how often its links were opened, and how often visitors then went to the brand's own channel.
- The operator sees the same for every brand. An owner sees only their own.
- The report says what each number means, until when it counts, and that it does not count sales. Missing data is named as missing, never shown as zero.
- Nothing shows who the visitors were.

**Out of scope:** comparing brands, cost for each click, exports, the dashboards of R1-FS19.
**Prerequisites:** TF-26.

# Technical tasks

## TF-25 (#153) — Campaign Module and Activity Control

- A Campaign module owns its data and follows the existing module rules. The architecture test that forbids it changes, and still forbids commerce, membership and payment.
- A new activity for campaigns is off by default and can be approved or paused, for everything or for one brand. Both showing campaigns and sending requests ask it.
- Spike CSP-CAM does not apply, because places are not limited. Against PostgreSQL, requests sent at the same moment never pass the limit of 3, and of two decisions at the same moment only one counts.

**Prerequisites:** TF-22 (#85), TF-07 (#70).

## TF-26 (#161) — Campaign Counts

- Showing a campaign, opening its links and going on to the brand's channel are counted as daily totals for each campaign.
- Counting follows the existing marketing rules: no identifier, no record of who did what, and no effect on the request when counting fails.
- Known bots and repeated loading are handled as the existing counts do.

**Prerequisites:** US-068, TF-16 (#79), US-030 (#30).

# Slices

- **R2-FS01 — Campaign requests and approval:** TF-25, US-064, US-065, US-066
- **R2-FS02 — Campaigns on the home page:** US-067, US-068
- **R2-FS03 — Seasonal collections:** US-069, US-070
- **R2-FS04 — Campaign results:** TF-26, US-071

US-026 (#26) stays separate. Products that an operator picks without payment never use the places of campaigns.
