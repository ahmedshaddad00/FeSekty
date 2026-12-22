# Admin portal: plan to match the Figma design

Date: 2026-12-22. Status: plan only, no code changed.
Design: Figma file `FE SEKTY`, pages `Dashboard` (15 screens) and `Authentication` (7 screens).
Code compared: `main` at `72349b0`, run locally at 1440 x 960.

The current pages were built from the older JPEG screens in `admin dashboard ux screen shoots`. Figma is different and newer. **Where they disagree, Figma wins.**

## 1. Evidence and its limits

| Source | Used for |
|---|---|
| Figma layer data, all 22 screens | Exact positions, sizes, texts |
| Figma render of `DASHBOARD` | Exact colours |
| Figma viewer images: 13 of the 14 other admin screens, 3 of 7 sign-in screens | Visual comparison |
| All admin pages, scripts, styles, menu and related services | Current behaviour |
| The running portal, all 15 admin pages and Sign in | Current rendering and sizes |

- Request Management (frame `Views`) is hidden under another frame. It, Forgot Password, Enter the Code, Password Changed and Create Account were compared by layer data only, not by image.
- Font sizes below are worked out from text heights. Colours outside the Dashboard are read from images. Confirm both in Figma before coding each screen.
- Not reviewed: Arabic (RTL) layout, small screens, dialogs. Figma has no design for them.

## 2. Decisions

| # | Question | Decision |
|---|---|---|
| D1 | Some working features are not in Figma: New route button, Universities (in Settings), Reject on a request, Start review, SOS tag, Remember me. Remove or keep? | Keep all of them, in Figma style. |
| D2 | Figma shows roles Super Admin, Manager and Support, and "2 super admins". The system has one `admin` role. Every row in Figma is still labelled "Admin". | Three portal roles: Super Admin (the existing `admin` role, full access), Support (complaints and reviews, read-only elsewhere) and Manager (no permissions until the business decides). Users and roles are managed on the ABP pages, in Figma style. |
| D3 | Figma lists pending applicants in the Drivers table (Approve / Ban, filter "Pending (1)"). | As in Figma: Approve and Ban. Ban on an applicant bans the account. |
| D4 | Figma filters say "Blocked" (Riders) and "Suspended" (Drivers), but the badges say "Banned". | Three separate statuses with three actions: Banned, Suspended and Blocked. |
| D5 | Figma shows 4 rows a page on most tables (Drivers 5, Routes 6, Notifications 6). The portal shows 10. | Exactly as Figma: 4 by default, Drivers 5, Admin 5, Routes 6, Notifications 6. |

"Exact copy" means layout, style and wording. Numbers and names stay real data from the database.

### Mistakes inside the Figma file: do not copy
- `Driver Applications`: all layers are stacked in the centre of the frame. Follow the Riders layout with this frame's texts.
- `Views` title is "@". Use "Request Management".
- Sidebar: the Settings label is apart from its icon, a line crosses Audit Log, and there is an empty slot after Reports.
- `Drivers`: two sidebar items are highlighted.
- `Reviews & Ratings`: the last rating bar touches the card edge.
- `Admin Management`: "Next" runs past the card edge.

## 3. Differences on every screen (fix once)

Files: `wwwroot/global-styles.css`, `global-scripts.js`, `dashboard-common.js`, `Menus/FeSektyMenuContributor.cs`.

### Colours

| Item | Now | Figma |
|---|---|---|
| Sidebar | `#12453A` | `#0F4A38` |
| Selected menu item | `#2F8A62` | `#2E7D5F` |
| Card, search field | `#FAF8F3` | `#FBFAF6` |
| Card border | `#E2DDD0` | `#E6E2D8` |
| Row lines, chart grid | `#E6E1D4` / `#E2DDD0` | `#F0EEE7` |
| Filter pill | `#ECE7DA` | `#EFEBE1` |
| Icon circle, green badge | `#DCEEE3` / `#D3EBDD` | `#CFE8DC` |
| Amber card, border, icon | `#FFF4D6`, `#F2B544`, `#FFE7A8` | `#FFF3D6`, `#E9B949`, `#F8E2A6` |
| Bell dot | `#B53030` | `#E5484D` |
| Page `#F4F1EA`, title `#12453A`, text `#1B2B26` | same | same |

### Layout and components

| Item | Now | Figma |
|---|---|---|
| Content edges | 288 to 1397 px | 284 to 1416 px |
| Gap between cards | 12 px | 16 px |
| Top bar | Faint box drawn around it | No box |
| Search | Page-specific hint, no icon; missing on Dashboard, Reports, Settings, Profile | "Search..." with icon, on every page, 239 x 39 |
| User button | Filled circle with initials, status always shown | Outlined 38 px circle with person icon |
| User menu | Name header, icons, red Log Out | Three plain rows with dividers, 222 x 168 |
| Menu item | x 6, width 248; text about 4 px off the icon | x 16, width 228, text and icon aligned |
| Selected sub-page | "Users" is green, sub-page is grey | Only the sub-page is green |
| Users group | Closed on other pages | Always open |
| Log Out | User menu only | Also at the bottom of the sidebar |
| Sidebar art | Wide skyline, pin cut off at the top | 148 x 167 art at the left, pin and dashed path complete |
| Icons | Bootstrap and Font Awesome, mixed weights | One thin outline set |
| Stat icon circles | Green, blue, red, amber | Green; amber only on the highlighted card |
| Growth arrow | Diagonal | Straight up arrow |
| Filter pills | 13 px text, 33.5 px high | 12 px text, 32 px high |
| Sort | "Sort:" label plus a select | One outlined pill, "Sort: Newest" |
| Filter button | None | On Riders, Requests, Rides |
| Export CSV | Outlined, with icon | Solid dark green, no icon |
| Table header | Capitals, extra side space above and left | Normal case, 12 px, 56 px high |
| Table row | 63 px | 72 px |
| Avatar in tables | 32 px | 38 px |
| Phone, Rides columns | Sometimes right-aligned | Left-aligned |
| Dates | Dec 15, 2026 | 15 Dec 2026 |

Figma does not say what the Filter button opens. Proposal: a small panel with date range and university.

## 4. Differences by screen

"Backend" means a service or DTO change is needed.

### Dashboard
- Row 2 should be Rides Overview and **Recent Activity**. Row 3 should be **Top Performing Routes** and **Needs Attention**.
- Remove the Top Drivers card. It stays in Reports.
- "Rides This Month" becomes "Total Rides". Figma pairs the label with "this month" growth, so keep the monthly number.
- Stat cards: 147 px high, 34 px number placed under the icon.
- Chart: solid grid lines, plain dots, bar icon beside the title.
- Routes: one line each with name, ride count, growth pill; star icon in the title.
- Needs Attention: text form "Open complaints: 14", dark title, outlined icon.
- Recent Activity: five rows, no View All, times such as "2 min ago".

### Riders
- "Active Today" becomes "Active Riders" with "+4% vs yesterday". **Backend:** yesterday's count.
- The Pending ID icon does not show at all today (empty circle).
- Rides shows the number only. Student ID shows the badge only.

### Drivers
- Applications card: main number is pending, with "1 pending · 0 granted" below.
- Pending filter and applicant rows (see D3). **Backend:** list and count must include pending applications.
- Rating shows a gold star with the number. Text should read "4 seats", not "4 Seats".

### Driver Applications
- Email in its own column, separate from the name.
- Column names: Driver, Email, University, Phone, Applied, Status, Actions.
- The amber card in Figma is unreadable because of the broken frame. Keep Pending Review amber.
- No Sort or Export in Figma. Keep Export if D1 is "keep".

### Request Management
- Filters show counts: All 24, Pending 8, Accepted 12, Rejected 4.
- Total card shows "+6% vs yesterday". **Backend:** daily counts.
- Second line under the rider is the email only.
- The View button is cut off on rows with three buttons today. Fix the column width.

### Complaints
- IDs such as `#C-212`. **Backend:** see section 5.
- Against shows the name only.
- In Review icon is a clock.

### Rides
- Add Fare column, "EGP 120". The data already exists (`TotalTripCost`).
- Rider column gets an avatar.
- Cancel button in the row for rides in progress. Today it is only inside the View dialog.
- Completed badge is green, not grey.
- Remove the Active filter from the bar; those rides stay under All.
- IDs such as `#4587`. **Backend:** see section 5.

### Routes
- Activate button on inactive route cards instead of Edit.
- Outlined pin in a 44 px circle; card 365 x 196.
- Pager links are underlined today. Remove the underline.

### Reports
- Card order: Total Rides, Average Rating, Completion Rate.
- Rating card is green with "1,082 reviews".
- Chart title follows the period: "Rides this week". Chart is lower: card about 300 px high, wider bars.
- Top Drivers: avatar, star icon, View All, and an Earnings column. **Backend:** sum of `TotalTripCost` for completed rides.
- "License #39004", not the bare number.
- Export PDF has no icon.

### Reviews & Ratings
- Remove the four stat cards at the top. They are not in Figma.
- Average card is left-aligned with a star icon in the corner.
- Row layout: comment under the name; Driver and date in their own columns.
- Remove the Driver and Rider filters.
- Flag appears only on the low rating in Figma. Proposal: show Flag for 2 stars and below.

### Admin Management
- Stat cards are broken today: label, number and note sit on one line, with no icon.
- Subtitle: "Manage admin accounts and permissions".
- Roles card counts `AppUser` and `Driver` today. Count admin roles only.
- Remove Export CSV and the empty space in the table.

### Audit Log
- Export CSV moves beside the title.
- Remove the Actions column. Open the same details by clicking the row.
- Badge colours by action: approve and resolve green, ban red, edit neutral. Today bans and edits share one colour.
- "Yesterday" shows the time too.

### Settings
- Preferences and Security side by side, equal height (555 x 312). Today they are stacked and narrow.
- Switch on: dark green. Switch off: warm grey.
- Texts: "When a driver applies to join", "When a new complaint is filed", "Summary every Monday".
- Universities: a third card below (see D1).

### Notifications
- Filled icon circle on unread rows too; dividers between read rows; title stays dark.
- Driver icon is a car, not a truck.
- Messages name the people involved, for example "Sara Hassan filed a complaint against Hany Fathy". **Backend:** build the message from the names when the event happens. Old rows keep their old text.

### Edit Profile
- Two equal cards, 304 px high. Remove the "Profile photo" heading.
- Upload photo is a solid neutral pill, 140 x 40. Cancel and Save are also 140 x 40.
- Fields are 44 px high with a neutral fill, not blue-grey.
- Texts: "Username", "JPG or PNG · Up to 2 MB".

### Sign-in screens (7)
Files: `Pages/Account/*`, `wwwroot/css/login.css`.

- Font is Poppins, not Inter. Titles are 40 px, not 26.
- Background: three large solid dark green drawings (wheel top right, front of a car bottom right, side of a car bottom left) instead of eight faint cars.
- Fields 60 px high with neutral fill; labels in regular weight; button radius smaller.

| Screen | Text and content to change |
|---|---|
| Sign in | "Welcome Back" plus subtitle; "Email Address"; "Sign In" |
| Forgot Password | "Forgot Password?", two-line subtitle, "Remember your password? Sign In" |
| Password Recovery | Green box with mail icon, "Your email address" and the masked email |
| Enter the Code | "We sent a 4-digit verification code to your email"; Resend goes above the button |
| Change Password | Subtitle, field hints, three rules |
| Password Changed | Two-line text; larger check mark |
| Create Account | Subtitle, field hints, "Already have an account? Login" |

- Sign in accepts a username too. Keep that working even though the label says Email Address.
- Password rules: the page lists five rules, while the server settings in code turn off the capital, small letter and symbol checks. Figma lists three: 8 characters, one capital, one number. Make the server enforce those three so page and server agree. **Backend.**

## 5. Backend work

| Item | Change | Migration |
|---|---|---|
| Short IDs | Sequence number on rides, join requests and complaints. Existing rows get numbers in creation order. | Yes |
| Drivers list | Include pending applications, plus a pending filter | No |
| Rider and request stats | Previous-day counts | No |
| Reports | Driver earnings | No |
| Notifications | Messages with real names | No |
| Admin stats | Admin roles only | No |
| Password policy | 8 characters, one capital, one number | No |

Mobile endpoints keep their current fields. New fields are added only.

## 6. Order of work

| Phase | Content | Done when |
|---|---|---|
| 0 | Answers to D1 to D5. Export icons, sidebar art and the three car drawings as SVG. | Files are in `wwwroot/images` |
| 1 | Section 3: colours, spacing, sidebar, top bar, cards, tables, buttons | Riders matches Figma at 1440 x 960 |
| 2 | Dashboard, Riders, Drivers, Driver Applications, Requests | Each matches side by side |
| 3 | Complaints, Rides, Routes, Reports, Reviews | Same |
| 4 | Admin Management, Audit Log, Settings, Notifications, Edit Profile | Same |
| 5 | Seven sign-in screens | Same, and the full sign-up and reset flows work |
| 6 | Section 5: migration first, then the rest | Tests pass, mobile API unchanged |
| 7 | Full check | List below passes |

Phase 6 can start beside phase 2, because it touches different files. The screens that need it are finished after it.

### Final check
1. Compare every screen with its Figma frame at 1440 x 960. Tolerance: 2 px for position, exact colours.
2. Try search, filters, sort, paging, export and every action on every page.
3. Check Arabic (RTL) and 768 px and 375 px widths. Every new text goes in both `en.json` and `ar.json`.
4. Run the existing test projects, and add tests for the backend items.
5. Run the mobile API checks again after the migration.

## 7. Risks
- **Figma access:** the Figma connector reached its usage limit on the Starter plan. The file opens for viewing, but icons and drawings must be exported by someone with access, or after the limit resets.
- **Theme:** the layout overrides LeptonX Lite with many `!important` rules. Changes in phase 1 affect every page, so check them all after it.
- **Existing data:** the short ID migration changes existing rows. Back up the database first.
- **Test data:** the local database has few records, so charts and tables look emptier than Figma. Compare with the demo seed on.

Nothing is committed, pushed or deployed until the owner asks for it.
