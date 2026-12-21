# CollegeERP Multi-College SaaS Platform — Step-by-Step End-to-End QA & Feature Testing Guide

This runbook walks you through testing **every feature across all 18 phases** of **CollegeERP** in dependency order—starting from a **clean production database (0 colleges)**, provisioning your Platform Super Admin, onboarding your first institution, running the full student/faculty/academic/finance/campus/HR/LMS/services/CMS/SaaS lifecycle in **INR (`₹`)**, verifying **multi-tenant isolation**, and running the **automated test suites**.

---

## Quick Reference

### Service Endpoints & Port Map

| Service | URL / Target | Notes |
| --- | --- | --- |
| **ERP Web Application** | `http://localhost:4200` | Angular 21 + PrimeNG + Tailwind UI (proxied `/api` to API) |
| **Public College Directory** | `http://localhost:4200/site` | Live multi-college public website directory |
| **Public Admission Portal** | `http://localhost:4200/admissions/portal` | Public online admissions & application submission |
| **Application Tracker** | `http://localhost:4200/admissions/track` | Public applicant status tracking |
| **Certificate QR Verifier** | `http://localhost:4200/verify-certificate` | Public QR & serial verification endpoint |
| **.NET Aspire Dashboard** | `http://localhost:15080` | OpenTelemetry traces, metrics, structured & console logs |
| **API Base & Health** | `http://localhost:5080/api/v1/system/status` | ASP.NET Core 10 REST API |
| **Scalar OpenAPI Docs** | `http://localhost:5080/scalar/v1` | Interactive API documentation (Super Admin / dev) |
| **SQL Server (Windows Auth)** | `APL-G7XWLM4` / `CollegeErpDb` | Local MSSQL instance used across API & Worker |

### Built-In System Roles (15)

`Platform Super Admin`, `Platform Support Admin`, `College Owner`, `College Admin`, `Principal`, `HOD`, `Faculty`, `Student`, `Parent`, `Accountant`, `Librarian`, `HR Manager`, `Hostel Warden`, `Transport Manager`, `Placement Officer`.

### Testing Rules & Conventions

1. **Follow sections 1 → 19 in order** on a clean database so upstream records (College → Academic Year → Department → Program/Course → Admissions → Student/Faculty → Timetable → Exams/Finance/LMS/Campus/HR/Services) exist cleanly for downstream modules.
2. **Currency & Locale**: All financial fees, concessions, fines, salaries, invoices, and SaaS plans must render in **INR (`₹`)** using Indian formatting (`en-IN` grouping, e.g., `₹14,999`, `₹1,25,000`).
3. **Zero-Console-Error Rule**: Keep Browser DevTools (`F12` → Console & Network) open. Confirm no unexpected `400`, `401` (after login), `404`, `429`, or `500` responses appear.
4. **UI Standards**: Verify expandable dialogs (click the top-right maximize icon on modal headers), smooth animations, Light/Dark theme consistency, and clean role-gated visibility (non-Super-Admin users must NOT see Platform Control Plane or developer-only diagnostics).
5. **Security Rule**: Never store real passwords in repository files or browser `localStorage`/`sessionStorage`. Browser auth uses secure `HttpOnly` cookies + CSRF token (`X-CSRF-TOKEN`).

---

## Section 1: Clean Production Setup, Startup & Platform Health (Phase 1)

### 1.1 Provision Clean Production Database & Super Admin

Run in PowerShell from `D:\.NetFullStack\.Net\College ERP`:

```powershell
# Clean existing demo/test rows (keeps EF migration history) and store Super Admin credentials in dotnet user-secrets
.\scripts\init-prod-admin.ps1 -ResetDemoData
```

When prompted interactively:
- **Email**: `<YOUR_SUPER_ADMIN_EMAIL>` (the Platform Super Admin email you configured)
- **Password**: `<YOUR_SUPER_ADMIN_PASSWORD>` (entered masked via `Read-Host -AsSecureString`; saved only to local `dotnet user-secrets`)

> Tip: Omit `-ResetDemoData` on subsequent runs if you want to keep your test data while updating/confirming `BootstrapAdmin` secrets.

### 1.2 Launch the Full Stack with .NET Aspire

```powershell
.\scripts\run-all.ps1 -UseAspire -SkipInstall
```

*(Non-Aspire fallback if needed: `.\scripts\run-all.ps1 -SkipInstall` starts API + Worker + Angular directly.)*

**Checklist:**
- [ ] **Aspire Dashboard** (`http://localhost:15080`) opens and shows `collegeerp-api`, `collegeerp-worker`, and `collegeerp-web` resources in **Running** state.
- [ ] **Structured Logs / Traces / Metrics** tabs in Aspire Dashboard populate live telemetry when hitting the web app.
- [ ] **Health & Status APIs**: Open `http://localhost:5080/api/v1/system/health` and `http://localhost:5080/api/v1/system/status` → both return HTTP `200 OK` with database connectivity reported healthy.
- [ ] **OpenAPI Docs**: Open `http://localhost:5080/scalar/v1` → v1 endpoints render cleanly.
- [ ] **Initial Web Load** (`http://localhost:4200`): Loads without console errors, infinite retries, or `429 Too Many Requests`.

---

## Section 2: Identity & Access Management — IAM (Phase 2)

### 2.1 Super Admin Sign-In & Auth Security

1. Navigate to `http://localhost:4200/auth/login`.
2. Confirm there are **no hardcoded quick-fill dev credential buttons** on the login page.
3. Sign in with `<YOUR_SUPER_ADMIN_EMAIL>` and `<YOUR_SUPER_ADMIN_PASSWORD>`.

**Checklist:**
- [ ] Login redirects smoothly to the authenticated workspace without `429` errors or `"An unknown error occurred"` banners.
- [ ] Inspect DevTools → Application → **Local Storage**: confirm **no JWT, password, or auth secrets** are stored.
- [ ] Inspect DevTools → Application → **Cookies**: confirm auth cookie is `HttpOnly` and CSRF cookie/header flows properly on state-changing `POST`/`PUT`/`DELETE` requests.
- [ ] Notification Bell in the topbar loads cleanly with **0 notifications** and **zero `400 Bad Request` errors** even when **0 colleges** exist yet.

### 2.2 Shell UI, Profile, Security & Diagnostics (Super Admin Only)

1. Click the **Top-Right Profile Avatar** to open the UKG/PeopleDoc-style Profile Popover.
2. Check Theme Switcher (**Light / Dark**) and navigate to `/settings/appearance`.
3. Open **UI Design System** (`/design-system`) and **Platform Health & Diagnostics** (`/overview`)—verify both load for Super Admin.
4. Open `/profile` → edit display details (first/last name, phone, bio/timezone `Asia/Kolkata`) and save.
5. Open `/settings/security`:
   - Test **Password Security Policy** validation (try weak password → inline accessible error; change password and revert or keep).
   - Enable **TOTP Multi-Factor Authentication (MFA)** → verify QR setup + verification code at `/auth/mfa`.
   - Inspect **Active Sessions / Devices** → sign in from an Incognito browser, verify 2 active sessions appear, click **Revoke Session** on the Incognito session, and confirm Incognito loses access immediately.
   - Inspect **Login History** table → verify IP, user agent, timestamp, and outcome rows.

### 2.3 Password Recovery, Invitations, Roles & Rate Limiting

1. In an Incognito window, test `/auth/forgot-password` and `/auth/reset-password`, plus `/auth/verify-email`.
2. Navigate to `/iam/users` (http://localhost:4200/iam/users):
   - Invite a test staff user (e.g., `principal@bharattech.edu.in`) → copy/open invitation link `/auth/accept-invitation` and complete registration in Incognito.
   - Test search, filter, sort, pagination, and lock/unlock user controls.
3. Navigate to `/iam/roles` (http://localhost:4200/iam/roles):
   - Verify all 15 built-in roles exist.
   - Create a custom role (e.g., `Dean of Academics`), open its **Permission Matrix** (`/iam/permissions`), toggle granular module permissions, and save.
4. *(Optional Security Check)* On an Incognito login screen, fail password attempts past threshold → confirm **Account Lockout** and rate-limiting responses return RFC 7807 `ProblemDetails`.

**Checklist:**
- [ ] Topbar Profile Popover aligns cleanly, never clips behind headers/sidebars, and keyboard navigation (`Tab`/`Esc`) works.
- [ ] Dialogs across IAM pages have working **Maximize / Expand** (`[maximizable]="true"`) and mask dismiss.

---

## Section 3: Multi-College SaaS Management (Phase 3)

### 3.1 Verify Subscription Plans (INR) & SaaS Dashboard

1. Navigate to `http://localhost:4200/saas/dashboard`.
   - With 0 colleges, confirm clean empty-state telemetry cards (Total Colleges `0`, MRR `₹0`, no `"An unknown error occurred"` error banner).
2. Navigate to `http://localhost:4200/saas/subscriptions`.
   - Verify seeded INR plans appear:
     - **Starter** (`₹14,999` / month)
     - **Growth** (`₹34,999` / month)
     - **Enterprise** (`₹79,999` / month)

### 3.2 College Registration, Onboarding & Workspace

1. **Test Self-Registration Flow**: In Incognito or separate tab, open `http://localhost:4200/auth/register-college`, submit a test college registration (e.g., `Deccan School of Management`), and confirm it appears under **Pending Approvals** on `/saas/dashboard` & `/saas/colleges`.
2. **Test Guided Onboarding Wizard**: Navigate to `http://localhost:4200/saas/onboarding` and onboard your primary institution:
   - **College Name**: `Bengaluru Institute of Technology & Sciences`
   - **Slug / Code**: `bits-blr` / `BITS`
   - **City / Country / Timezone / Currency**: `Bengaluru`, `India`, `Asia/Kolkata`, `INR`
   - **Subscription Plan**: `Enterprise (₹79,999/mo)`
   - **Primary Campus**: `Electronic City Main Campus`
   - **College Admin Email**: `admin@bitsblr.edu.in` (assign existing or invite new admin)
3. Navigate to `http://localhost:4200/saas/colleges`:
   - Approve any pending registration, filter/search colleges, open `/saas/colleges/:collegeId` detail view, inspect usage limits, tenant audit logs, and test **Suspend / Activate** & **Tenant Data Export**.
4. Navigate to `http://localhost:4200/saas/features`:
   - Toggle feature entitlements per plan/college and confirm saves persist.
5. Switch the top **College Context Bar** to `BITS` (`bits-blr`) and open `http://localhost:4200/college/workspace`:
   - Update college profile, upload/set custom logo, configure primary/accent theme colors, contact phone/address, add a second campus (`Whitefield City Campus`), and configure academic defaults (`INR`, grading mode).

**Checklist:**
- [ ] College selector in the header populates immediately after onboarding without needing a hard browser refresh.
- [ ] All subscription revenue metrics, plan cards, and usage limits show **`₹` INR**.

---

## Section 4: College Administration (Phase 4)

Ensure active context is `Bengaluru Institute of Technology & Sciences (BITS)`. Create baseline academic structure in order:

1. **Overview** (`http://localhost:4200/admin/overview`):
   - Verify live summary cards for departments, programs, courses, rooms, and notices.
2. **Structure** (`http://localhost:4200/admin/structure`):
   - Create **Departments**: `Computer Science & Engineering (CSE)`, `Electronics & Communication (ECE)`, `Management Studies (MBA)`.
   - Create **Program**: `Bachelor of Technology (B.Tech)` under CSE.
   - Create **Course**: `B.Tech Computer Science & Engineering` (4 Years / 8 Semesters).
   - Create **Branch**: `AI & Data Science` (`AIDS-2026`).
   - Create **Sections**: `Section A` (capacity 60) and `Section B` (capacity 60).
3. **Curriculum** (`http://localhost:4200/admin/curriculum`):
   - Create **Academic Year**: `2026-27` (mark Active/Current).
   - Create **Semesters**: `Semester 1 (Odd 2026)`, `Semester 2 (Even 2027)`.
   - Create **Subjects**: `CS101 - Data Structures & Algorithms` (4 credits), `CS102 - Database Management Systems` (4 credits), `CS103L - DSA Lab` (2 credits).
4. **Facilities** (`http://localhost:4200/admin/facilities`):
   - Create **Buildings**: `Aryabhata Academic Block`, `Ramanujan Lab Complex`.
   - Create **Classrooms / Labs**: `AB-101` (Lecture Hall, cap 70), `RL-204` (Computer Lab, cap 40).
5. **Calendar** (`http://localhost:4200/admin/calendar`):
   - Configure **Working Days** (Mon–Fri / Mon–Sat), add **Holidays** (`Independence Day`, `Republic Day`, `Diwali Break`), and add **Academic Calendar** milestones (Orientation, Mid-Sem Exams, End-Sem Exams).
6. **Governance** (`http://localhost:4200/admin/governance`):
   - Publish a **College Notice** (`Welcome to Academic Year 2026-27`).
   - Create a **Document Template** (`Bonafide Certificate Template`), an **Approval Workflow**, and update **Configuration Settings**.
7. **Data Operations Check**:
   - On Structure/Curriculum tables, verify **Search, Column Sorting, Filtering, and Server-Side Pagination**.
   - Test **Excel Export** (downloads `.xlsx`) and **Bulk Import** using a sample CSV/Excel template.

**Checklist:**
- [ ] All Admin tabs align cleanly; expand dialogs via the maximize icon and confirm smooth layout.
- [ ] Bulk Import rejects malformed rows with row-level validation errors and imports valid rows cleanly.

---

## Section 5: End-to-End Admission Management (Phase 5)

1. **Configure Admission Cycle** (`http://localhost:4200/admissions/cycles`):
   - Create Cycle: `B.Tech & MBA Admissions 2026-27`, Program/Course: `B.Tech CSE`, Application Fee: `₹1,200`, Registration Fee / Seat Acceptance Deposit: `₹25,000`, Reservation/Category quotas (General/OBC/SC/ST/EWS), and publish it to the public portal.
   - Configure custom **Application Form Fields** (e.g., 12th PCM %, JEE/KCET Rank, Hostel Required toggle).
2. **Submit Public Application** (`http://localhost:4200/admissions/portal/bits-blr` or `/admissions/portal`):
   - Complete the animated multi-step wizard as candidate **`Aarav Sharma`** (`aarav.sharma@example.in`):
     - Step 1: Personal & Guardian details
     - Step 2: Course & Category selection
     - Step 3: Academic marks & Entrance rank
     - Step 4: **Document Upload** — upload a real `.pdf` or `.png` file (e.g., 12th Marksheet, ID Proof) and verify upload succeeds with preview/filename shown
     - Step 5: Pay `₹1,200` Application Fee (test gateway confirmation) and **Submit Application**
   - Repeat quickly for 2 more candidates (`Priya Nair`, `Rohan Verma`) so merit ranking & waitlisting can be tested.
   - Copy the generated **Application Tracking Number** (e.g., `BITS-APP-2026-...`).
3. **Track Public Application** (`http://localhost:4200/admissions/track`):
   - Enter Application Number + Email/DOB → verify status timeline shows `Submitted / Under Review` with uploaded documents and fee receipt in `₹`.
4. **Review Drawer & Document Preview** (`http://localhost:4200/admissions/applications`):
   - Locate `Aarav Sharma`, click **Review** → verify the side drawer/dialog opens **cleanly above the blurred backdrop** (every button, tab, and preview inside is clickable!), inspect the uploaded document preview, and approve **Eligibility Verification**.
5. **Entrance Exam, Merit, Seat Allocation & Enrollment** (`http://localhost:4200/admissions/selection`):
   - Create an Entrance Exam / Counseling Schedule, record scores, and click **Generate Merit List**.
   - **Allocate Seat** to `Aarav Sharma`, **Issue Offer Letter**, waitlist/reject one test candidate to test both branches.
   - Record/confirm seat acceptance fee (`₹25,000`) and click **Confirm Enrollment** → verify **Student ID** (e.g., `BITS26CSE001`) is automatically generated.
6. **Admissions Dashboard** (`http://localhost:4200/admissions/dashboard`):
   - Verify funnel charts (Submitted → Verified → Merit → Allocated → Enrolled) update live.

**Checklist:**
- [ ] Document upload works without 400/500 errors and previews cleanly inside the Review drawer.
- [ ] Review drawer is never blocked or blurred by its own backdrop.
- [ ] Enrolled applicant automatically appears in the **Students Directory** (Section 6).

---

## Section 6: Student Information System & Student Portal (Phase 6)

1. **Student Directory & Profile** (`http://localhost:4200/students/directory`):
   - Search `Aarav Sharma` (`BITS26CSE001`), open `/students/profile/:studentId`.
   - Edit & verify **Personal Info**, **Guardian Info**, **Emergency Contacts**, **Document Management**, **Digital Student ID Card** (check photo/details & print layout), **Academic History**, and **Communication History** log.
2. **Lifecycle Operations** (`http://localhost:4200/students/operations`):
   - Register student to `Academic Year 2026-27`, `Semester 1`, `Section A`, and enroll in subjects `CS101`, `CS102`, `CS103L`.
   - Test **Student Requests**, **Disciplinary Record** add/resolve, **Student Certificates** issuance.
   - On a secondary test student (`Priya Nair`), test **Branch Transfer**, **Promotion**, **Suspension / Reactivation**, **Withdrawal**, and **Alumni Conversion**.
3. **Create/Verify Student Login & Student Portal** (`http://localhost:4200/students/portal`):
   - Invite/link a Student user account for `Aarav Sharma` via `/iam/users` (role: `Student`), or inspect as Admin/linked user.
   - Open `/students/portal` and verify:
     - Clean **non-admin UI** (no Platform Control Plane, no Design System link, no API/OpenAPI dev pills).
     - Widgets load with real data (not fake static numbers): **Academic Overview**, **Attendance %**, **Upcoming Classes**, **Timetable**, **Exam Schedule**, **Results**, **Assignments**, **Fee Dues (`₹`) & Payment History**, **Notifications**, **Announcements**, **Documents**, **Certificates**, **Library Books**, **Hostel Details**, **Transport Details**, **Support Requests**, and **Profile Settings**.

---

## Section 7: Faculty Management & Faculty Portal (Phase 7)

1. **Onboard Faculty** (`http://localhost:4200/faculty/directory` & `/faculty/operations`):
   - Onboard 2 faculty members: `Dr. Kavita Rao` (`EMP-CSE-001`, Professor, `CSE`) and `Prof. Arjun Mehta` (`EMP-CSE-002`, Assistant Professor, `CSE`).
   - Open `/faculty/profile/:facultyId` → add **Qualifications** (`Ph.D. Computer Science, IISc`), **Employment History**, **Documents**, and **Administrative Performance Records**.
2. **Allocations, Workload & Leave** (`http://localhost:4200/faculty/operations`):
   - Assign `Dr. Kavita Rao` to `CS101 (Section A)` and `CS103L (Section A)` and check **Workload Summary** hours.
   - Submit a **Faculty Leave Request** (`Casual Leave`, 1 day) and **Approve** it; configure a **Substitution** assigning `Prof. Arjun Mehta`.
   - Publish a **Faculty Announcement**.
3. **Faculty Portal** (`http://localhost:4200/faculty/portal`):
   - Verify **Today's Classes**, **Weekly Timetable**, **Assigned Subjects**, **Student Lists**, **Attendance Entry**, **Assignment Management**, **Exam Responsibilities & Marks Entry**, **Leave Requests**, **Notifications**, and **Academic Calendar**.

---

## Section 8: Timetable & Attendance — Including Scannable QR (Phase 8)

1. **Master Timetable & Conflict Detection** (`http://localhost:4200/timetable-attendance/timetables`):
   - Create timetable slots for `Section A`:
     - Mon 09:00–10:00 → `CS101` | `Dr. Kavita Rao` | Room `AB-101`
     - Mon 10:00–11:00 → `CS102` | `Prof. Arjun Mehta` | Room `AB-101`
   - **Conflict Test**: Try scheduling `Dr. Kavita Rao` or Room `AB-101` simultaneously at Mon 09:00–10:00 for `Section B` → verify backend **Conflict Detection** blocks double-booking with clear details.
   - **Publish Timetable**, verify **Timetable Version History**, and test assigning a **Substitute Faculty** for a slot.
2. **Manual, Bulk & Biometric Attendance** (`http://localhost:4200/timetable-attendance/attendance`):
   - Configure attendance policy rules (e.g., minimum `75%` threshold, late grace window `10 min`, shortage alert trigger).
   - Mark **Manual / Bulk Attendance** for `CS101` (`Aarav Sharma` = Present, another = Late/Absent).
   - Try submitting a duplicate entry for the exact same slot & date → verify **Duplicate Attendance Prevention** blocks or requires explicit correction mode.
   - Test **Biometric Integration** payload/sync action if enabled in Attendance Operations.
   - Submit an **Attendance Correction Request** and **Approve** it.
3. **Live Scannable QR Attendance (End-to-End)**:
   - On `/timetable-attendance/attendance`, start a **Live QR Attendance Session** for `CS101` (valid e.g. 5–15 minutes).
   - Confirm a **crisp ISO/IEC 18004 SVG QR Code** renders with 4-module quiet zone, **Copy QR Link**, **Copy Token**, and **Save SVG** buttons.
   - **Test Scan / Check-in**:
     - Either copy the QR URL (format `/timetable-attendance/my-schedule?qr=<token>`) and open it as the enrolled Student user, OR scan the QR SVG with a phone camera (using LAN URL if on local network) / paste the QR token in `/timetable-attendance/my-schedule`.
   - Confirm instant check-in toast + attendance record marked **Present** in real time.
4. **Analytics & Shortage Alerts** (`http://localhost:4200/timetable-attendance/analytics`):
   - Verify attendance percentage charts, animated status bars, and **Attendance Shortage Alerts** (including parent notification trigger for `<75%`).

---

## Section 9: Examination Management & Results (Phase 9)

1. **Exam Setup** (`http://localhost:4200/exams/setup`):
   - Configure **Grading System** (10-point CGPA scale: `O=10 (90–100)`, `A+=9 (80–89)`, `A=8`, ..., `F=0 (<40)`).
   - Create **Exam Type** (`End Semester Theory`) & **Exam Cycle** (`Odd Sem End-Term Dec 2026`).
   - Schedule `CS101` & `CS102`, allocate **Exam Hall** (`AB-101`), generate **Seating Arrangement**, assign **Invigilator** (`Prof. Arjun Mehta`), add questions to **Question Bank** & compose a **Question Paper**, and download/preview **Student Hall Tickets**.
2. **Marks Entry, Verification, Approval & Publication** (`http://localhost:4200/exams/marks-results`):
   - Enter **Internal Assessment** + **Practical** + **End-Sem Theory** marks for `Aarav Sharma`.
   - Advance workflow: **Submit Marks** → **Verify Marks** → **Approve Marks**.
   - Click **Publish Results** → confirm **GPA / CGPA** calculates automatically.
   - **Immutability Security Check**: Attempt to edit marks directly after publication → verify backend **forbids silent mutation** and preserves **Result Version History & Audit Logs**.
   - Test **Revaluation Request** & **Supplementary / Backlog Tracking** on a failed/borderline test mark.
3. **Grade Cards, Transcripts & Analytics** (`http://localhost:4200/exams/grade-cards` & `/exams/dashboard`):
   - Preview and print **Grade Card / Official Transcript** for `Aarav Sharma`.
   - Inspect **Exam Analytics** pass/grade distribution charts on `/exams/dashboard`.

---

## Section 10: Finance Management in INR `₹` (Phase 10)

1. **Configuration** (`http://localhost:4200/finance/configuration`):
   - Configure **Tax Rule** (e.g., `Exempt - Educational Tuition 0%` and `Hostel/Mess GST 5%`).
   - Create **Fee Structure** (`B.Tech CSE Sem 1 Fee 2026-27`): Tuition `₹85,000`, Exam Fee `₹3,500`, Lab Fee `₹6,500` (Total `₹95,000`), with **2-Installment Plan** and **Late Fee** rule (`₹100/day`).
   - Create **Scholarship / Concession** (`Merit Scholarship 20%` = `₹17,000` off).
2. **Student Fee Assignment, Invoices & Collection** (`http://localhost:4200/finance/operations`):
   - Assign Fee Structure + Concession to `Aarav Sharma` → generate **Invoice** (`₹78,000` net payable).
   - **Online Payment Flow**: Initiate online checkout (with **Idempotency Key**) for Installment 1 (`₹40,000`); confirm **zero card numbers/CVV** are captured or stored, webhook/gateway verification marks payment **Paid**, and a **Receipt** generates in `₹`.
   - **Offline Payment Flow**: Record a Demand Draft / NEFT payment (`₹38,000`, UTR reference) → **Verify Offline Payment** → confirm balance becomes `₹0`.
   - Send **Fee Reminder** for an unpaid student and test **Refund Request** (`₹2,000` caution deposit refund) → **Approve Refund**.
3. **Dashboard & Ledger** (`http://localhost:4200/finance/dashboard` & `/finance/ledger`):
   - Inspect revenue charts, collection vs. outstanding dues cards in **`₹`**.
   - Run **Payment Reconciliation**, inspect **General Ledger** debit/credit entries, and download **Accounting Export (CSV/Excel)**.

---

## Section 11: Learning Management System — LMS (Phase 11)

1. **Course Authoring** (`http://localhost:4200/lms/authoring`):
   - Create LMS Course linked to `CS101 - Data Structures & Algorithms` (`Dr. Kavita Rao`).
   - Add **Learning Modules**:
     - `Module 1: Asymptotic Complexity & Arrays` with a **Video Lesson**, **PDF Material**, and **Lecture Notes**.
   - Create an **Assignment** (`Implement Linked List & Stack`, max marks `25`, due in 7 days).
   - Build **Quiz Question Bank** (3 MCQs) and publish an **Online Quiz**.
   - Post a **Course Announcement** and configure **Content Access Controls** (enrolled section only).
2. **Student Course Player** (`http://localhost:4200/lms/catalog` → `/lms/courses/:courseId`):
   - Open `CS101` in the Course Player: watch/mark lesson complete → confirm **Progress Bar** advances.
   - Submit **Assignment** (upload file/text), then as Faculty grade it (`23/25` + **Faculty Feedback**).
   - Take the **Interactive Quiz**, submit answers, and verify auto-scored result.
   - Post a reply in the **Discussion Forum**.
   - Complete remaining lessons → download **Course Completion Certificate**.
3. **Learning Analytics** (`http://localhost:4200/lms/analytics`):
   - Verify completion rates, average quiz scores, and engagement charts.

---

## Section 12: Campus Operations (Phase 12)

1. **Library** (`http://localhost:4200/campus/library`):
   - Add Book (`Introduction to Algorithms`, ISBN `9780262046305`) with 3 **Barcoded Copies** (`LIB-0001..0003`).
   - **Issue Book** (`LIB-0001`) to `Aarav Sharma`.
   - Test **Reservation** (by another student), **Renewal**, and **Return** (test overdue date to verify **INR late penalty calculation** and Library Reports).
2. **Hostel** (`http://localhost:4200/campus/hostel`):
   - Create **Hostel Building** (`Vikram Sarabhai Boys Hostel`), **Room** (`H-204`, 2-bed AC, `₹48,000/sem`), and **Allocate Bed** to `Aarav Sharma`.
   - Record **Check-In**, log a **Visitor Entry**, log & resolve a **Hostel Complaint** (`Wi-Fi router check`), record **Check-Out** on a secondary bed, and check **Hostel Occupancy Report**.
3. **Transport** (`http://localhost:4200/campus/transport`):
   - Add **Driver** (`Ramesh Gowda`), **Vehicle** (`KA-01-ER-2026`, 40-seat bus), **Route** (`Route 4: Indiranagar → Electronic City`) with **Stops** (`Domlur`, `Koramangala`, `Silk Board`), and **Transport Fee** (`₹18,000/sem`).
   - Assign `Aarav Sharma` to Route 4, log **Vehicle Maintenance**, create a **Trip Schedule**, send a test **GPS telemetry ping** via GPS hook, and inspect **Transport Report**.

---

## Section 13: HR & Placement in INR `₹` (Phase 13)

1. **HR Employees & Leave** (`http://localhost:4200/hr/employees`):
   - Manage **Designations**, inspect onboarded employee records & **Documents**, record **Employee Attendance**, configure **Leave Policies** (Casual/Earned/Sick), approve/reject **Leave Requests**, and test **Exit Management** on a dummy staff record.
2. **Configurable Payroll & INR Payslips** (`http://localhost:4200/hr/payroll`):
   - Configure **Statutory Payroll Rules** (editable percentages/slabs for PF/ESI/Professional Tax — verify no hardcoded tax formulas).
   - Create **Salary Structure** for `Dr. Kavita Rao` in **`₹`** (e.g., Basic `₹85,000`, HRA `₹34,000`, Special Allowance `₹21,000` = Gross `₹1,40,000`).
   - Run **Monthly Payroll**, generate & preview **Payslip** (all earnings/deductions in `₹`), and submit/approve a **Reimbursement** (`₹4,500` conference travel).
3. **Placement Hub** (`http://localhost:4200/placement/hub`):
   - Register **Company** (`Infosys / Zoho Campus Partner`) & **Recruiter**, launch a **Placement Drive** (eligibility: min CGPA `7.0`, branch `CSE`, CTC `₹12,50,000 LPA`).
   - Submit a **Student Application + Resume**, schedule **Interview Rounds**, advance **Selection Stages**, issue **Offer Letter (`₹12,50,000`)**, log an **Internship** (`₹35,000/month` stipend), add an **Alumni Placement Record**, and inspect **Placement Statistics**.

---

## Section 14: Notification & Automation Engine (Phase 14)

1. **Notification Center** (`http://localhost:4200/notifications/center`):
   - Review/customize **Tenant Notification Templates** (Fee Reminder, Attendance Shortage, Exam Published).
   - Configure user **Notification Preferences** across **In-App, Email, SMS, Push, WhatsApp**.
   - Send a **Single & Bulk Notification** and schedule a **Future Notification**.
   - Verify **Delivery Status**, **Retry Count**, and **Dead-Letter Replay** controls.
2. **Real-Time SignalR & Worker Check**:
   - Trigger an event (e.g., publish a notice or dispatch a notification) → confirm the **Topbar Notification Bell** badge increments live without page reload via **SignalR**.
   - Check the **Aspire Dashboard** (`http://localhost:15080`) Console Logs for `collegeerp-worker` to observe **Transactional Outbox / Hangfire** background processing cleanly without exceptions.

---

## Section 15: Parent Portal & Student Services + QR Certificates (Phase 15)

1. **Parent Portal** (`http://localhost:4200/services/parent-portal`):
   - Create/link a **Parent** user (`parent.sharma@example.in`) to student `Aarav Sharma` (`BITS26CSE001`).
   - Open `/services/parent-portal` (as Parent or Admin preview) and verify:
     - **Linked Student Profile**, **Attendance Overview**, **Academic Results**, **Fee Dues & Payments (`₹`)**, **Timetable**, **Faculty Communication** message thread, **Announcements**, **Student Progress**, **Notifications**, and **Parent-Teacher Meeting (PTM) Request**.
2. **Student Services & Approval Chains** (`http://localhost:4200/services/student-services`):
   - Configure a multi-stage **Approval Chain** (e.g., Mentor → HOD → Registrar).
   - Submit **Bonafide Certificate**, **Transfer / Migration / No-Dues** request, **Grievance**, and **Helpdesk Ticket**.
   - Step through the approvals until Certificate status = **Issued** (generates serial e.g. `BITS-BON-2026-001`).
3. **Scannable Certificate QR & Public Verification**:
   - On the issued certificate, click **Show QR** → confirm crisp QR SVG modal renders with **Save SVG** and **Copy Verification Link**.
   - Open `http://localhost:4200/verify-certificate` (and `/verify-certificate/<SERIAL_CODE>`) in an **Incognito** window → confirm **Verified Authentic Certificate** displays student name, college, issue date, and serial without requiring login.

---

## Section 16: Reporting & Analytics (Phase 16)

Navigate to `http://localhost:4200/reporting/analytics`:

1. Test all **13 Report Categories**:
   `Admissions`, `Enrollment`, `Attendance`, `Academic Performance`, `Examination Results`, `Fee Collection`, `Outstanding Dues`, `Faculty Workload`, `Library Usage`, `Hostel Occupancy`, `Transport Utilization`, `Placement Statistics`, `Subscription Analytics`.
2. Apply **Date Range** and **Custom Filters** (Department, Academic Year, Status) → verify charts and summary KPIs recalculate smoothly.
3. Click **Export PDF** → verify **QuestPDF** downloads a clean formatted `.pdf` with INR `₹` figures.
4. Click **Export Excel** → verify **ClosedXML** downloads a clean `.xlsx` workbook.
5. Create a **Scheduled Report**, trigger background generation, and inspect **Report History & Download Tracking** counters.

---

## Section 17: College Website & Public CMS (Phase 17)

1. **Website CMS Studio** (`http://localhost:4200/website/cms`):
   - Configure **Homepage Hero** (title, tagline, hero image URL, Admission CTA link to `/admissions/portal/bits-blr`), **About College**, **Navigation Menu**, custom **CMS Pages** (`Research & Innovation` with slug `research`), and **SEO Metadata** (meta title, description, OG image).
   - Add **News & Events**, **Announcements**, **Photo Gallery** & **Video Gallery** items, **Placement Highlights**, and **Download Center** prospectus PDF.
   - Click **Publish** on draft content (verify draft → published content workflow).
2. **Public Website Verification**:
   - Open `http://localhost:4200/site` → verify `Bengaluru Institute of Technology & Sciences` appears in the **Public College Directory** with live branding.
   - Click into `http://localhost:4200/site/bits-blr`:
     - Inspect Homepage hero, animated sections, **Departments**, **Courses**, **Faculty Directory**, **News & Events**, **Photo Gallery Lightbox**, **Video Gallery**, **Placement Highlights**, and **Download Center**.
     - Navigate to custom CMS page `http://localhost:4200/site/bits-blr/p/research`.
     - Click the **Apply Now** button → verify it routes directly to `http://localhost:4200/admissions/portal/bits-blr`.
     - Submit the **Public Contact Form** → return to `/website/cms` inbox and confirm the inquiry arrived.
     - Check the **XML Sitemap** link/endpoint returns valid `<urlset>` XML for the college's published pages.

---

## Section 18: Advanced SaaS Commercial Platform (Phase 18)

Sign in as **Platform Super Admin** and switch to platform-level routes:

1. **SaaS Operations** (`http://localhost:4200/saas/operations`):
   - Toggle a **Feature Flag** and verify scoped evaluation.
   - Create a **Platform Announcement** banner.
   - Open **Support Tickets** (submit as College Admin, respond/resolve as Platform Super Admin).
   - Inspect **Platform-Wide Audit Dashboard** with cross-tenant action logs.
   - Briefly test **Maintenance Mode** (enable for non-admins → verify Incognito non-admin sees maintenance notice while Super Admin still retains access → **disable Maintenance Mode immediately afterward**).
2. **Commercial Platform** (`http://localhost:4200/saas/commercial`):
   - Test **Trial Period / Renewal**, **Plan Upgrade & Downgrade** (e.g., `Growth ₹34,999` ↔ `Enterprise ₹79,999`), and **Subscription Invoices** in `₹`.
   - Inspect **Usage Metering** (students, staff, storage, API calls vs. plan limits; verify backend enforces plan/feature limits).
   - Configure **Custom Domain** & **White-Label Branding**.
   - Create an **Outbound Webhook** endpoint & **API Access Key** (verify secret key displays once and stores hashed).
   - Verify **Tenant Offboarding** workflow controls (do NOT offboard your primary active college unless testing cleanup at the end).

---

## Section 19: Multi-Tenant Isolation, Role Hygiene & UI/UX Verification

Perform these final cross-cutting checks before signing off:

1. **Strict Multi-Tenant Isolation**:
   - Onboard a **2nd College** (`Mumbai School of Engineering`, slug `mse-mum`) via `/saas/onboarding` with its own College Admin (`admin@msemum.edu.in`).
   - Sign in as `admin@msemum.edu.in`:
     - Verify `MSE` cannot see any students, faculty, notices, fee invoices, or websites belonging to `BITS`.
     - Using browser DevTools or Scalar/HTTP client, send a request targeting a `BITS` resource ID or tampering `X-Target-College-Id` to `BITS`'s TenantId → **MUST return `403 Forbidden` or `404 Not Found` (never leak `BITS` data)**.
2. **Non-Super-Admin UI Cleanliness**:
   - Logged in as `College Admin`, `Faculty`, `Student`, and `Parent`, verify the sidebar & topbar **DO NOT display**:
     - `Platform Control Plane` / SaaS admin routes
     - `UI Design System` (`/design-system`)
     - `API Connected` / `OpenAPI Docs` buttons
     - `Platform Health & Diagnostics`
3. **Accessibility, Responsiveness & Theme**:
   - Toggle **Light / Dark Theme** across dashboards, charts, tables, and portals → verify readable contrast everywhere.
   - Resize viewport to **Mobile (`375px`)** & **Tablet (`768px`)** → verify collapsible mobile sidebar drawer and responsive table horizontal scrolling.
   - Press `Tab` across forms/dialogs → verify visible focus rings and `Esc` closes modals cleanly.

---

## Section 20: Automated Test Suite & Build Verification

Run the complete automated verification suite from `D:\.NetFullStack\.Net\College ERP`:

### Backend (.NET 10 Build & All 4 Test Projects)

```powershell
# 1. Domain unit tests (60 tests)
dotnet test .\tests\CollegeERP.Domain.UnitTests\CollegeERP.Domain.UnitTests.csproj

# 2. Application unit tests (52 tests)
dotnet test .\tests\CollegeERP.Application.UnitTests\CollegeERP.Application.UnitTests.csproj

# 3. Clean Architecture & Modular Monolith boundary tests (4 tests)
dotnet test .\tests\CollegeERP.ArchitectureTests\CollegeERP.ArchitectureTests.csproj

# 4. End-to-End API, Auth, Tenant Isolation & Integration tests (31 tests)
dotnet test .\tests\CollegeERP.Api.IntegrationTests\CollegeERP.Api.IntegrationTests.csproj
```

*Expected result:* **147 / 147 .NET tests pass with 0 failures.**

### Frontend (Angular Lint, Production Build & Vitest Unit Tests)

```powershell
cd .\web\college-erp-web

# 1. ESLint / code quality check
npm run lint

# 2. Production Angular AOT bundle build
npx ng build --configuration production

# 3. Unit tests (QR encoder, ProblemDetails idempotency, TenantContext, components - 61 tests)
npx ng test --watch=false
```

*Expected result:* **0 lint errors, clean production build, and 61 / 61 Angular tests pass across 47 test files.**
