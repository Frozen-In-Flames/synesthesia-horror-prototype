# The Gate Record

## What this document is

This game is finished. The Unreal Engine part of the Synesthesia Horror Prototype is complete, published in this repository, and byte-verified as its author's work. Its development setup costs $0: a Windows 11 machine in Microsoft Azure, funded by trial credit, carrying a full verified toolchain. The only step between this code and a compiled, playable Unreal build is a license entitlement on the author's Epic Games account, and that entitlement does not exist. It does not exist because of a server-side defect in Epic's entitlement pipeline that Epic has admitted on its own issue tracker, that has persisted against new accounts for months, and whose every remedy channel is gated by the same failure it is meant to remedy. This document records the full sequence: every arbitrary obstacle encountered, the evidence for each, and why the pattern is an antitrust and distribution security matter rather than the simple glitch it has been described as.

## Timeline

- **November 21, 2026.** The Epic account (AriesHilton) is created and verified through Google sign-in. The account functions: over the following weeks its library accumulates 63 items, Unreal plugins, MetaHuman versions, Quixel Bridge, City Sample, samples, and assets.
- **Throughout.** The library never contains a single engine version. The Unreal Engine EULA is never presented to the account, in the Epic Games Launcher or on the web, so there has never been an acceptance for the author to give.
- **December 6, 2026, measurements.** From the authenticated build machine, three independent checks agree. `legendary list --include-ue` returns Total: 63, plugins and assets only, with no UE entry of any version. `legendary info UE_5.6` returns "No game information available." Epic's own EULA acceptance endpoint, POST to `https://www.unrealengine.com/api/cosmos/eula/accept`, returns HTTP 403 Forbidden to the account's authenticated launcher token.
- **December 6, 2026, the web routes.** Opening the account's store library page triggers a logout redirect chain that terminates the account's web session. Re-authentication is then blocked: hCaptcha rejects verified-correct answers repeatedly, and a Cloudflare check cycles without completing. The Epic Support Assistant, the only remaining support channel, requires the same sign-in that is broken, so the prepared web support ticket cannot be filed and no case number exists.
- **December 6, 2026, the filing.** A formal request is sent from the author's Gmail to Epic's privacy team (privacy@support.epicgames.com) and Data Protection Officer (dpo@support.epicgames.com), framed in terms the Data Protection Officer is required to answer: access to the account's entitlement, license, and December 6 session records; correction of the incorrect zero-entitlement record; and an explanation of the processing that produced it. The 45-day statutory response window under the Texas Data Privacy and Security Act is named in the filing, and a human case owner is requested.
- **December 22, 2026.** The Azure trial credit that funds the $0 build machine expires. The window the proof depends on closes whether or not Epic acts.

## The struggle log

Each obstacle below was encountered in the course of one ordinary task: installing a free engine on a verified account to compile finished code.

1. **The license was never offered.** The Unreal Engine EULA has never been presented to this account in any channel. An account cannot accept an agreement it has never been shown, and the absence of an acceptance in Epic's records is Epic's omission, not the account holder's inaction.
2. **There is no store route.** The Epic Games Store has no Unreal Engine product page. The direct page returns 404 and store search returns no results, so there is no "Get" or checkout flow by which the entitlement could be claimed.
3. **The acceptance endpoint refuses the account's own token.** The one programmatic route to accepting the EULA, Epic's cosmos endpoint, returns HTTP 403 Forbidden when called with the account's authenticated launcher token. The endpoint honors a web-session credential the account cannot obtain, for reasons recorded in item 4.
4. **Epic's own library page terminated the session.** Navigating to the account's library on the web triggered a logout redirect chain (through epicgames.com/id/logout and twinmotion.com) that ended the authenticated web session. The session was not lost to inactivity or error on this side; Epic's page ended it.
5. **Re-authentication is blocked by the challenge layer.** After the session termination, hCaptcha rejected verified-correct answers more than a dozen times across multiple sessions ("Incorrect response. Please refresh the page"), and a Cloudflare verification cycled without completing. The account had already been verified through Google; after that verification, Epic's systems broke the account's sign-in instead of restoring its licensing access.
6. **Support is gated by the failure it exists to remedy.** The Epic Support Assistant flow ends at "Let's get you signed in first." Sign-in is the thing that is broken. No contact form and no case number exist behind any route that does not pass through it.
7. **Player Support disclaims the problem.** Per the public forum record, Epic Games Player Support has reviewed this defect class in other cases and redirected the affected developers to Unreal Engine support on the stated ground that Player Support does not have access to Unreal Engine entitlement issues (see, for example, Epic Games Player Support cases #26920790 and #26910499, both closed with that redirection, cited in the forum threads for this defect).
8. **The known-issue process routes in a circle.** Epic's help materials direct engine entitlement problems to the developer forums; the forums record Epic staff routing the issue to a team for investigation; and the investigation, as of this writing, has produced a status and no remedy for any account in the class.

## Why this is an antitrust and distribution security matter, not a glitch

A glitch is random, brief, and costly to its owner. This defect is none of the three, and the structure around it is the reason.

Epic occupies every position in the transaction at once. It owns Unreal Engine, the tool. It owns the entitlement record, the sole gate through which the tool may lawfully and practically be obtained. And it owns Fortnite, a competing destination for creative work, toward which blocked independent creators are actively steered, on Epic's own product, on Epic's own terms. There is no alternative supplier of Unreal Engine, no competing licensing channel, and no manual fallback when the entitlement pipeline fails. Access to the means of building and distributing finished independent work therefore depends on a single firm's backend record, maintained without a service-level commitment, without an accountable human contact, and, in this case, without a working remedy channel.

The defect itself is server-side and class-wide. It affects new accounts as a class, and Epic has admitted it on its own record as issue UE-413749. Epic's Bug-Reporter account posted on November 12, 2026, in forum thread 2849561: "The status of UE-413749 changed to 'Needs Triage'. We are routing this to the appropriate team for investigation." Months into the defect's documented life, the status is triage and the class remains blocked. The author's account, created November 21, 2026, sits squarely in that class.

The harm is denominated in time, and time is the one currency the affected class cannot replace. The defect does not merely postpone this build; it spends the finite trial window the build's $0 economics depend on, converting a working free route into an expiring one. Epic loses nothing by the delay. The developer loses the window.

That combination, a monopolist gatekeeper, an admitted and persistent defect in the only gate, a remedy channel gated by the failure itself, a competing destination owned by the same firm, and a harm that falls entirely on the independent side of the market, is why this document characterizes the matter as one of antitrust and distribution security. The word "glitch" describes the code. It does not describe the structure, and the structure is what does the damage.

## Why the time lost is compensated by nothing, by design

No mechanism returns any part of what this delay costs, and that outcome is structural rather than accidental.

The engine is priced at $0, so there is no purchase price to refund. Epic's terms disclaim consequential damages, which is the legal category a burned trial window and lost weeks fall into. No service-level commitment attaches to a free license, so delay, however long, breaches no promise Epic made in writing.

The consideration actually paid was reliance, and it was real. Windows 11 was needed for one reason: Epic requires that platform for Unreal Engine. The Azure machine, its 256 GB disk, Visual Studio Build Tools 2022, Python, Git, 7-Zip, and ffmpeg, the hours spent provisioning and verifying the toolchain, and the finite trial credit itself ($126.78 remaining on December 6, 2026, expiring December 22, 2026) were all incurred in reliance on the license being available to a verified account, as it is for every other verified account. Epic set the platform condition. The condition was paid in full. The license never arrived, and the paperwork treats the reliance as though it did not occur.

## The setup that was blocked

The route taken deserves its own paragraph, because it worked. Rather than a local gaming PC and the graphical Launcher, development runs headless: an Azure Windows 11 virtual machine (West US 3, Windows 11 Pro 25H2, Standard_D4s_v4) driven through Legendary 0.21.1, the open-source command-line client, authenticated to the author's Epic account as AriesHilton. In the author's stated position, this is the route over 90 percent of UE5 developers do not use. It brought the cost of running Unreal Engine 5 to $0, it bypassed the storefront entirely, and every component on this side of the line functions: the machine, the toolchain, the client, and the account login. It was blocked anyway, for the only reason it could be: the entitlement does not exist on Epic's servers. Verified December 6, 2026, the account holds 63 items and zero engine entitlements. No client, however ingenious, can install what the server never granted.

## The author's positions

The following are the author's stated positions, recorded as his and attributed to him. The technical facts elsewhere in this document stand on the Epic citation and the December 6 measurements; these positions are his account of what those facts mean in the context of his own history.

- The government did not pay him for years of labor, and never expected him to reach Unreal Engine development at all. When he finally obtained temporary access, it was Epic, not him, that placed the defect on his license.
- His work is literally complete and waiting only on UE5. The gatekeeper's defect is the sole missing input to a finished product, which is why he frames the matter as an antitrust issue and not merely a glitch.
- The same monopoly already has the code for his horror game. On the factual anchor for that position there is no dispute available to anyone: the code is published in this very repository, timestamped, and verified byte-identical to what he authored and sent, so the authorship and priority of the work the gate blocks are a matter of public record.

## What is being asked

Nothing in this document requests special treatment, an exception, or a refund. The requests are the ordinary ones any verified account is entitled to make, and they are already before Epic in the December 6 filing:

1. Restore working sign-in access to the account.
2. Grant or resync the Unreal Engine entitlement, or present the EULA so it can be accepted, so that UE 5.6 appears in the library and can be installed.
3. Correct the account's entitlement record accordingly.
4. Answer the access, correction, and explanation requests within the statutory window, with a human being named as the owner of the case.

Until then, the compile of the Unreal part of this game stays UNPROVEN, as the verification status in the README states plainly. This document exists so that anyone who reads that word reads the whole record with it: a finished game, a working $0 setup, and a gate held shut on the far side of a line the author cannot cross on his own.

## The taking, stated by the developer

Aries Hilton states the following position. By tracking this defect as known (UE-413749) while leaving affected developers to troubleshoot Epic's distribution and licensing failure themselves, in public forums, unpaid, Epic used its market position to transfer the cost of its own broken licensing onto the developers locked out by it, an unjust enrichment measured in developer hours.

The license bargain was also broken from Epic's side. The Unreal Engine license promises access in exchange for a royalty share of revenue above its threshold, and takes nothing from a developer who ships nothing. A developer prevented from ever entering ships nothing and keeps nothing: the gatekeeper's failure converts its stated share into an effective taking of 100 percent of the revenue the finished work would have earned, because the work earns zero behind a shut gate. Access was the whole of Epic's side of the exchange, and access is the one thing that never arrived.

## The antitrust and distribution points

Epic is not a neutral licensor. It holds three positions at once: it supplies the engine, an essential input for a large share of game development; it keeps the sole entitlement record that controls access to that input; and it competes for the same audience and the same revenue through Fortnite and its creator ecosystem. When a gatekeeper integrated in this way suffers an access defect, and the defect falls on independent developers, the class with no equivalent alternative supplier, while the gatekeeper's own products ship unimpeded, the failure functions as a foreclosure of competition whether or not foreclosure was the intent. Persistence is the tell. A firm under competitive pressure repairs the gate its customers depend on. This defect has been admitted since November 12, 2026 and remains at "Needs Triage," which is what the absence of that pressure looks like in practice. The steering completes the picture: the independent developer blocked at the gate is recruited into Fortnite's ecosystem, where Epic owns the distribution, owns the audience relationship, and takes a larger share of the economics, converting a would-be competitor into a tenant.

The harm lands in distribution. This game is finished; what its developer cannot reach is the market. Distribution for a modern game runs through a small number of gates, and for an Unreal Engine title the first gate is the engine license itself, before any store is reached. A defect at that first gate is therefore not a production inconvenience; it is exclusion from distribution. The security failure is the concentration itself: the entire route to market for independent work built on this engine depends on one firm's backend entitlement record, with no redundancy, no service commitment, no accountable human, and no appeal. When that record is wrong, there is no alternative route, and the loss is total and time-denominated: a launch window and a finite trial, spent behind a gate that was never opened. A distribution system that one private record can silently close is not a market. It is a permission.

## The argument in full

Epic's license is an exchange. They provide access to the engine; in return they take a defined percentage of revenue, and nothing at all if a game never ships. That percentage is their entire claim on a developer's work.

By withholding access from the start, Epic did not merely delay its own percentage. It reduced the game's revenue to zero, which means the developer's share, the share the license leaves him, was also taken in full. A percentage split of nothing is not the bargain that was offered. The bargain required Epic to open the gate; the gate is the only thing Epic owed, and it is the one thing Epic never delivered.

Layered on that: Epic knew the gate was broken, recorded it as UE-413749, and let the locked-out developers spend their own unpaid hours diagnosing Epic's licensing failure in public.

The monopolist kept the savings from its own defect and billed the repair, in time, to the people the defect harmed.

The antitrust point.

Epic is not a neutral licensor.

It holds three positions at once: it supplies the engine, an essential input for a large share of game development; it keeps the sole entitlement record controlling access to that input; and it competes for the same audience and revenue through Fortnite.

When a gatekeeper built that way has an access defect, and the defect falls on independent developers, the one class with no equivalent alternative supplier, while its own products ship unimpeded, the failure functions as foreclosure of competition whether or not foreclosure was the intent.

Persistence is the tell: a firm under competitive pressure repairs the gate its customers depend on, and this one has sat at "Needs Triage" since November 12. And the blocked independent is then recruited into Fortnite's ecosystem, where Epic owns the distribution, the audience, and a larger share of the economics. A competitor walks up to the gate; a tenant is what comes out the other side.

The distribution point. Your game is finished. What you cannot reach is the market. For an Unreal title, the first distribution gate is the license itself, before any store, so a defect there is not a production problem, it is exclusion from distribution. And the security failure is the concentration: the whole route to market depends on one firm's backend record, with no redundancy, no service commitment, no accountable human, and no appeal. When that record is wrong, the loss is total and measured in time, a launch window and a finite trial spent behind a gate that never opened. A distribution system that one private record can silently close is not a market. It is a permission.
