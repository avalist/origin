# Release 2 campaign planning handoff

Approved on 2027-01-01. It covers [US-064 to US-071, TF-25 and TF-26](release-2-business-stories.md), all at source revision 1. The [spec registry](../specs/_index.yaml) holds the prerequisites and slice membership, and GitHub was read back and matches it.

| Slice | Parent | Why it is a slice |
| --- | --- | --- |
| R2-FS01 | [#163](https://github.com/avalist/origin/issues/163) | Requests, decisions and reserved days. It gives a result in the portals without public pages. |
| R2-FS02 | [#164](https://github.com/avalist/origin/issues/164) | Showing and stopping belong together, because nothing may appear that cannot be stopped. |
| R2-FS03 | [#165](https://github.com/avalist/origin/issues/165) | Seasons are prepared by operators and can be released later. |
| R2-FS04 | [#166](https://github.com/avalist/origin/issues/166) | Results need campaigns that are shown. It does not wait for R1-FS19. |

## Decisions

- Work starts before Release 1 ends, with synthetic data. Campaigns stay off in real use until gate L3-M is passed and the activity is approved.
- A Product Launch takes the place of the normal product on its day of the home page stage, with the label. `/new-releases` does not change.
- Only the owner asks for a campaign. One request counts for each calendar month.
- The image of a Brand Spotlight comes from the published storefront, because uploads stay off outside Development until files are scanned for malware.
- CSP-CAM is not a separate spike. Its evidence on simultaneous approvals is part of TF-25, because places are reserved by whole days and there is no paid allowance. A result that changes the design sends the spec back for revision.
- A new published version of a product stops its campaign until an operator approves it again.
- Prices, payment and membership wait for Release 3. The type, approved days and days shown are kept, so that billing can use them later.

## Open

- Gate L3-M, including the policy on labels (VAL-60) and on places (VAL-61), before real use.
- US-026 (#26) must not use the places of campaigns.

R2-FS03 and R2-FS04 can run at the same time after R2-FS02.

Next: `cp-to-spec R2-FS01`.
