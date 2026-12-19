# 007 — Reproducible deployment of the Dark Vessels exam demo

Created: 2026-12-19
Status: Draft for owner review
Trace: DEV-11, QR-13, QR-16, DV-DEP-01

## Purpose

As the project owner, I want to deploy a tested version of Dark Vessels to one
Hetzner VM, demonstrate each infrastructure layer during the exam and recover
the application if a release or restart fails.

## Scope

The demo must support sign-in, area selection, simulated checkout, background
processing and reopening a saved result using deterministic fixture data.
It must work without Copernicus credentials or live requests. Live previews,
ML experiments and real payments are outside this change.

## Acceptance criteria

1. Reproducible release. A second operator can follow the documented steps on
   a clean host, identify the exact tested images and start the application
   without building source on the VM. A failed check blocks release.

2. Database initialization. An explicit maintenance step prepares the
   operational and Identity schemas on fresh storage. Running it twice
   preserves users, roles and orders. It creates no demo accounts. An unknown
   existing schema stops the procedure without resetting data.

3. Access. An authorized exam user can sign in. Anonymous visitors and users
   from another organization cannot read the user's saved orders or results.
   Public registration and shared fixture passwords are disabled. The owner
   must approve how exam accounts are provisioned before public access.

4. Network and secrets. The public domain serves the demo over HTTPS. HTTP
   redirects to HTTPS. Authentication cookies require HTTPS. Database and
   application ports are private, and administrative access is restricted.
   Secrets stay out of source control, images, logs and report evidence.

5. Health and persistence. Operators can distinguish a running web process
   from a ready application. An unavailable database or stale worker heartbeat
   prevents readiness. After container replacement and a VM stop and restart,
   the user can sign in and reopen the same completed order.

6. Recovery. An operator can restore both databases and protected application
   keys from encrypted off-host backups into an isolated environment, verify
   the saved result and record recovery time. A failed release has a tested
   path back to a compatible application and database version.

7. Evidence. Record the release identifier, test results, deployment steps,
   health responses, browser demonstration, restart and recovery outcomes.
   Distinguish local, hosted CI and VM evidence. Mark unverified checks open.

## Schedule and completion

Target VM setup on 23 December 2026, functionality freeze on 27 December and
report submission on 29 December. Schedule no work from 30 December through
2 January. The personal submission fallback is 5 January 2027.

Keep the demo available through the 21 January 2027 exam. After the owner
confirms access is no longer needed, archive the agreed evidence and data,
then remove billable resources. Deployment is complete only when the remote
verification checklist passes. A successful CI run alone is insufficient.
