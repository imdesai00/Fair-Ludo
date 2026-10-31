# Getting this game onto your tablet

## The one hard fact
**The Unity Editor cannot run on a tablet** (iPad, Android tablet or Fire tablet). It only runs on Windows, macOS and Linux.
So someone has to run Unity on a real computer (or a rented cloud one) at least once to produce the APK. This sandbox cannot do
it either: Unity's download and licence servers are blocked here, and I have never been able to build or run the game.

Installing the finished game on a tablet is the easy part (below).

## First: which tablet?
* **Android tablet** (Samsung, Lenovo, Xiaomi, Pixel Tablet, Fire tablet...): works. The game is an Android app.
* **iPad / iPhone**: this build **will not install**. iOS needs a different pipeline (a Mac, Xcode, an Apple developer account). It is not set up. Tell me if you need it.

## Ways to get a build, easiest first

### A. Borrow a computer for about an hour (recommended)
Any Windows/Mac/Linux computer with ~30 GB free disk, ~16 GB RAM is comfortable (8 GB is tight). Follow the steps from my earlier
answer (summary): install Unity Hub and **Unity 6 LTS + Android Build Support (OpenJDK, SDK & NDK)**; create a **Universal 3D** project;
copy `Assets/Game`, `Assets/Plugins`, `Assets/Editor` from this repo into it; *Project Settings > Player*: **Active Input Handling = Both**,
**Portrait**; then **Ludo > Build > 1. Apply Android release settings** and **Ludo > Build > Android debug APK**.
Most of the time is installs and the first build (10-20 minutes).

### B. A cloud computer, driven from your tablet's browser
Rent a Windows or Linux desktop by the hour (a cloud PC or remote desktop service), install Unity there exactly as in A, build, and download the APK.
You do not need a GPU just to build. It costs a few dollars and the Unity Editor will feel slow over a remote screen, but it works from a tablet. I cannot vouch for any
specific provider's current prices or limits; check them yourself.

### C. A cloud build service, after A or B has been done once
Once a Unity project exists with `ProjectSettings/` and `Packages/` committed to the repo, a build can run without your own computer:
* **Unity Build Automation** (Unity's own): configured in a browser; Unity's 2026 pricing gives accounts a monthly free build-minute allowance, and going over blocks builds until you add a card. Check the numbers on [Unity's pricing page](https://unity.com/en/products/pricing-updates) and the [DevOps charges article](https://support.unity.com/hc/en-us/articles/34748492914964-Understanding-Unity-DevOps-charges).
* **GameCI on GitHub Actions**: needs a Unity *Personal* licence activated by hand into repository secrets, which has to be redone periodically ([GameCI activation docs mirror](https://proxy-dev.blitzz.co/proxy/123456/game.ci/docs/github/activation) - verify against game.ci). Your repo's Actions currently fail to start jobs at all (see the last merge notes), so fix Actions/billing first.
I did **not** prepare this path: it needs exact Unity and URP package versions and a one-time project export that I cannot produce or test without Unity, and a wrong guess gives you a confusing failed build.

## Installing the APK on the tablet
1. Get the file onto the tablet: upload it to Google Drive / email it to yourself / copy by USB cable.
2. Open the `.apk` in the tablet's *Files* app. Android asks to allow installs from that app ("Install unknown apps"): allow it for Files or Chrome, once.
3. Install, open, play. If Play Protect warns about an unknown developer, that is normal for a self-built debug APK.
4. The debug APK contains ARM64 (every modern tablet) and x86_64 (emulators and a few Intel tablets).

## Tablets are supported (verified by tests, not by eye on a device)
The board, the four player cards and the top bar are tested to fit on portrait screens from 9:21 phones to 4:5 tablets (including 10:16 and 3:4).
On squarer screens the board is deliberately drawn a little smaller so the cards never overlap it or the top bar (this was a real bug I found:
the top cards collided with the top bar on a 3:4 tablet). Preview: `docs/preview/tablet_3x4_hud.png` (approximate HUD mock over the real 3D render).
The game is portrait-only; on a tablet held sideways it stays portrait.

## When you have the APK
Install it, then send me screenshots (main menu, a match with the four cards, settings) and your tablet model. I fix what looks off.
