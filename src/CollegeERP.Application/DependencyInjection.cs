using CollegeERP.Application.Abstractions;
using CollegeERP.Application.System;
using CollegeERP.Domain.Modules;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CollegeERP.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddSingleton(new ModuleDescriptor(
            Key: "platform",
            Name: "Platform Foundation",
            Version: "1.0.0",
            SchemaName: "platform",
            Description: "Core multi-tenant foundation, audit logging, outbox messaging, and system health diagnostics.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "identity",
            Name: "Identity & Access Management",
            Version: "1.0.0",
            SchemaName: "identity",
            Description: "ASP.NET Core Identity, cookie/OIDC authentication, MFA, sessions, RBAC, and granular permissions.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "tenancy",
            Name: "Multi-College SaaS Management",
            Version: "1.0.0",
            SchemaName: "tenancy",
            Description: "Multi-tenant college onboarding, approvals, campuses, branding, subscriptions, feature gating, usage limits, and data exports.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "administration",
            Name: "College Administration",
            Version: "1.0.0",
            SchemaName: "admin",
            Description: "Departments, programs, courses, branches, subjects, sections, buildings, classrooms, academic calendars, holidays, working days, notices, templates, and approval workflows.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "admissions",
            Name: "Admission Management",
            Version: "1.0.0",
            SchemaName: "admissions",
            Description: "Public admission portals, configurable forms & workflows, entrance exams, counseling, merit lists, reservation quotas, seat allocation, fee payments, offer letters, and student enrollment.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "students",
            Name: "Student Information System",
            Version: "1.0.0",
            SchemaName: "sis",
            Description: "Complete student lifecycle management, profiles, guardians, emergency contacts, documents, ID cards, course/semester registrations, promotions, transfers, disciplinary records, certificates, communications, and student portal.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "faculty",
            Name: "Faculty Management",
            Version: "1.0.0",
            SchemaName: "faculty",
            Description: "Faculty onboarding, profiles, qualifications, employment history, department/subject/class allocations, timetable, workload management, attendance, leave approvals, substitutions, announcements, performance records, and faculty portal.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "timetable",
            Name: "Timetable & Attendance",
            Version: "1.0.0",
            SchemaName: "timetable",
            Description: "Master timetable scheduling, faculty and room/lab allocations, conflict detection, availability, publishing, version history, substitutions, manual/bulk/QR/biometric attendance, corrections, shortage alerts, parent notifications, and analytics.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "exams",
            Name: "Examination Management",
            Version: "1.0.0",
            SchemaName: "exams",
            Description: "Configurable grading systems, exam types, cycles, scheduling, hall & invigilator allocations, seating, hall tickets, question banks & papers, marks verification & approval, versioned result publication, revaluations, supplementary backlogs, transcripts & grade cards.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "finance",
            Name: "Finance & Fee Management",
            Version: "1.0.0",
            SchemaName: "finance",
            Description: "Course and semester fee structures, tax configuration, installment plans, concessions & scholarships, late fees, replaceable online payment gateway with HMAC webhook verification and idempotency keys, offline receipts, refunds, fee reminders, payment reconciliation, double-entry general ledger, and accounting exports.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "lms",
            Name: "Learning Management System",
            Version: "1.0.0",
            SchemaName: "lms",
            Description: "Course content modules, video & PDF lessons, lecture notes, assignments & grading, question banks, timed auto-graded online quizzes, discussion forums, announcements, faculty feedback, content access policies, progress analytics, and completion certificates.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "campus",
            Name: "Campus Operations",
            Version: "1.0.0",
            SchemaName: "campus",
            Description: "Library catalog, ISBN & barcode circulation, hostel buildings/rooms/beds/visitors/complaints, and transport vehicles/routes/drivers/trip schedules/GPS telemetry.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "hr",
            Name: "Human Resources & Payroll",
            Version: "1.0.0",
            SchemaName: "hr",
            Description: "Employee onboarding & records, designations, leave policies & approvals, attendance, configurable statutory payroll rules, salary structures, payroll processing, payslips, reimbursements, documents, exits, and HR analytics.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "placement",
            Name: "Placement & Career Services",
            Version: "1.0.0",
            SchemaName: "placement",
            Description: "Registered companies & recruiters, placement drives with eligibility rules, resume management, applications, selection stages, interview schedules, offer letters, internships, alumni placements, and placement statistics.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "notifications",
            Name: "Notification & Automation Engine",
            Version: "1.0.0",
            SchemaName: "notifications",
            Description: "Multi-channel notification dispatch (Email, SMS, In-App, Push, authorized WhatsApp), SignalR real-time hub, transactional outbox, exponential-backoff retries, dead-letter queue replay, preferences, templates, and scheduled automation jobs.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "services",
            Name: "Parent Portal & Student Services",
            Version: "1.0.0",
            SchemaName: "services",
            Description: "Parent-student portal with linked student profiles, academic/attendance/fee oversight, faculty communication, meetings, configurable certificate approval workflows with audit trails, QR-verifiable certificates, grievances, and helpdesk.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "reporting",
            Name: "Reporting & Analytics Engine",
            Version: "1.0.0",
            SchemaName: "reporting",
            Description: "Centralized multi-tenant analytics across 13 ERP categories with role-based dashboards, drill-down charts, PDF/Excel exports, scheduled reports, and download audit logs.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "website",
            Name: "College Website & CMS",
            Version: "1.0.0",
            SchemaName: "cms",
            Description: "Configurable public college website, navigation builder, content publishing workflow, photo/video galleries, download center, SEO metadata, XML sitemap, and contact inquiry triage.",
            IsEnabled: true));

        services.AddSingleton(new ModuleDescriptor(
            Key: "saas-platform",
            Name: "Advanced SaaS Platform",
            Version: "1.0.0",
            SchemaName: "saas",
            Description: "Commercial plan upgrades/downgrades, renewals, invoices, usage metering, onboarding automation, custom domains, white-label branding, tenant offboarding, support tickets, announcements, feature flags, maintenance mode, audit dashboard, integrations, HMAC webhooks, and API keys.",
            IsEnabled: true));

        services.AddSingleton<IModuleRegistry, ModuleRegistry>();

        return services;
    }
}
