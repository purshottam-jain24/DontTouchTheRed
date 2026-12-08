# Don't Touch the Red: Google Play listing

Everything needed to publish the game in the Google Play Console, in the order the Console asks for it.
Copy the text blocks as they are. Images are in this folder.

---

## 0. Before the first upload

| Item | Value | Status |
|---|---|---|
| Upload file | `Builds/DontTouchTheRed-1.0.0.aab` (30.6 MB), built with `Tools/build_release.sh` | ✅ ready |
| Package name | `com.donttouchthered.game` | ⚠️ **permanent after the first upload**: change it now if you want your own (e.g. `com.<yourname>.donttouchthered`) |
| AdMob IDs | `Assets/Scripts/Ads/AdMob/AdMobConfig.cs` (app, rewarded and interstitial) | ✅ set: release builds show real ads |
| Privacy policy URL | https://donttouchthered.hlptechnologies.com/privacy-policy/ | ✅ live |
| app-ads.txt | live on the game site; **also needed at** `https://www.hlptechnologies.com/app-ads.txt` | ⏳ add to the main site |
| Upload key | `../release-keystore/` (outside the repo) | ⚠️ back it up privately |

Upload key fingerprints (the Console may ask for these, e.g. to link Firebase or AdMob):

```
SHA-256: B6:13:82:1B:9D:C8:03:7B:60:8F:7C:94:9C:98:7D:4D:09:40:E9:7E:5D:65:67:2A:E2:47:EA:77:9F:34:99:12
SHA-1:   96:B2:EE:B9:B0:D5:3B:7F:06:29:87:25:B0:85:6B:92:4D:D8:91:ED
```

---

## 1. Create app

| Field | Answer |
|---|---|
| App name | Don't Touch the Red |
| Default language | English (United States) – en-US |
| App or game | Game |
| Free or paid | Free |
| Declarations | Accept the Developer Program Policies and US export laws |

---

## 2. Main store listing (Grow users → Store presence → Main store listing)

**App name** (30 characters max)

```
Don't Touch the Red
```

**Short description** (80 characters max)

```
Tap green and blue, never red. A fast, calm reflex game with a daily challenge.
```

**Full description** (4000 characters max)

```
Circles appear. Tap the green and blue ones. Never touch the red.

Don't Touch the Red is a quick, minimalist reflex game that is easy to learn and hard to put down. Every tap counts, and every 50 points the game gets faster, the circles get smaller and more reds join in. How far can you go before you slip?

• Green circles give 1 point, blue circles give 3, and one touch of red ends the run
• Smooth difficulty: Beginner, Intermediate and Expert phases, then an endless mode
• Daily Challenge: the same circles for every player each day, with a target to beat and a streak to keep
• 12 achievements to unlock
• Background themes you unlock as your best score grows
• Fair by design: no red ever appears under your finger, and there's always a safe circle on screen
• Calm, dark design with soft glows, gentle sounds, optional music and haptic feedback
• Short runs that are perfect for a quick break, and you can restart in a second
• Continue a run by watching an optional ad, up to 3 times
• Works offline. No account, no sign-in

Keep your eyes sharp and your fingers off the red.
```

### Graphics

| Asset | File | Play requirement |
|---|---|---|
| App icon | `icon-512.png` | 512 × 512 PNG, up to 1 MB |
| Feature graphic | `feature-graphic-1024x500.png` | 1024 × 500 PNG or JPEG |
| Phone screenshots | `screenshots/1-home.png` … `5-settings.png` (1080 × 2160) | 2–8 images |
| Tablet screenshots | not needed (leave empty) | optional |

Screenshot order: 1 Home · 2 Gameplay · 3 Game over · 4 Daily Challenge · 5 Settings.

---

## 3. Store settings (Grow users → Store presence → Store settings)

| Field | Answer |
|---|---|
| App category | Game → **Arcade** |
| Tags | Arcade, Casual, Reflex (choose up to 5 from Google's list) |
| Email address | contact@hlptechnologies.com (shown publicly on the store page) |
| Phone number | leave empty |
| Website | https://donttouchthered.hlptechnologies.com |
| External marketing | allow (default) |

---

## 4. App content (Policy and programs → App content)

### Privacy policy
https://donttouchthered.hlptechnologies.com/privacy-policy/

### Ads
**Yes, my app contains ads.**

### App access
**All functionality is available without special access** (no login).

### Content rating (IARC questionnaire)
- Email: contact@hlptechnologies.com
- Category: **Game**
- Violence, fear, sexuality, language, controlled substances, crude humour: **No** to all
- Gambling or simulated gambling: **No**
- Users can interact or exchange content: **No**
- Shares user's location with others: **No**
- Digital purchases: **No**
- Expected result: **Everyone / PEGI 3 / IARC 3+**

### Target audience and content
- Target age groups: **13–15, 16–17, 18 and over**. Do **not** select under 13 (that brings in the Families policy and restricted ad settings).
- Could the app unintentionally appeal to children? **No**.

### News app
**No.**

### Data safety
The game itself stores everything on the phone and sends nothing. The Google Mobile Ads SDK collects the data below.

| Question | Answer |
|---|---|
| Does your app collect or share any of the required user data types? | **Yes** |
| Is all user data encrypted in transit? | **Yes** |
| Do you provide a way for users to request that their data be deleted? | **No** (nothing is stored on a server; ad data is handled by Google) |

Data types (for each: **Collected** and **Shared**; processed ephemerally **No**; collection **required**):

| Data type | Purposes |
|---|---|
| Location → Approximate location | Advertising or marketing, Fraud prevention, security and compliance |
| App activity → App interactions | Analytics, Advertising or marketing |
| App info and performance → Crash logs | Analytics |
| App info and performance → Diagnostics | Analytics |
| Device or other IDs → Device or other IDs | Advertising or marketing, Fraud prevention, security and compliance |

### Advertising ID
**Yes**, the app uses the advertising ID. Purpose: **Advertising or marketing** (and Analytics). The ads SDK adds `com.google.android.gms.permission.AD_ID`.

### Government apps · Financial features · Health
**No** to all three.

### Permissions in the build (for reference)
`INTERNET`, `ACCESS_NETWORK_STATE` (the game), plus what the ads SDK adds: `AD_ID`, `ACCESS_ADSERVICES_AD_ID`, `ACCESS_ADSERVICES_ATTRIBUTION`, `ACCESS_ADSERVICES_TOPICS`, `WAKE_LOCK`, `FOREGROUND_SERVICE`. No sensitive permissions, so no extra declarations are needed.

---

## 5. Releases

### Testing first
New personal developer accounts must run a **closed test with at least 12 testers opted in for 14 days in a row** before Google allows a production release. Plan for this:

1. **Testing → Internal testing**: create a release, upload the `.aab`, add yourself as a tester. Install from the opt-in link to check the Play version works.
2. **Testing → Closed testing**: create a track, add 12+ testers (email list or Google Group), upload the same or a newer `.aab`, and keep it running for 14 days.
3. **Production**: apply for access when the Console allows it, then create the production release.

### Play App Signing
Accept **Play App Signing** when asked (the default). Google keeps the app signing key; you keep the upload key in `release-keystore/`.

### Release details for version 1.0.0

| Field | Value |
|---|---|
| App bundle | `DontTouchTheRed-1.0.0.aab` |
| Version name | 1.0.0 |
| Version code | 1 |
| Release name | 1.0.0 |

Release notes (en-US):

```
<en-US>
First release of Don't Touch the Red: tap green and blue, never red. Daily challenge, 12 achievements and unlockable themes.
</en-US>
```

### Countries
All countries (default), or pick your launch countries.

### Every later update
Raise `VersionCode` (and `Version`) in `Assets/Scripts/Editor/BuildScript.cs`, run `Tools/build_release.sh`, upload the new `.aab`. Google rejects a bundle whose version code isn't higher than the last one.

---

## 6. Technical facts

| | |
|---|---|
| Engine | Unity 6000.6.11f1, IL2CPP |
| Minimum Android | 8.0 (API 26) |
| Target Android | 16 (API 36) |
| CPU | arm64-v8a (64-bit) |
| Download size | about 28 MB |
| Orientation | Portrait |
| Ads | Google AdMob (rewarded + interstitial), consent through Google's UMP form |
| Works offline | Yes (ads need internet) |

---

## 7. After launch

- Link the app in AdMob to its Play Store listing (AdMob → Apps → App settings).
- `app-ads.txt` is live at https://donttouchthered.hlptechnologies.com/app-ads.txt. Add the same line to https://www.hlptechnologies.com/app-ads.txt too:
  `google.com, pub-9454253022801833, DIRECT, f08c47fec0942fa0`
- In AdMob → Apps → app-ads.txt, check that AdMob finds it (it can take a day after the app is live).
- Never tap your own live ads.
