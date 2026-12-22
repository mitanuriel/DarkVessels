# 007 — Reproducible deployment of Dark Vessels

Created: 2026-12-19
Status: Approved
Trace: DEV-11, QR-13, QR-16, DV-DEP-01

## Purpose

An operator can deploy a tested version of Dark Vessels to a single Hetzner
VM, verify that each service is working and recover the application after a
failed release or restart.

## Scope

The deployed application must support sign-in, area selection, simulated
checkout, background processing and reopening a saved result using
deterministic fixture data. These workflows must run without Copernicus
credentials or live requests. Live previews, ML experiments and real
payments are outside this change.

## Acceptance criteria

1. Reproducible release. A second operator can follow the documented steps on
   a clean host, identify the exact tested images and start the application
   without building source on the VM. Successful push or manual CI on the current main
   revision triggers publication after all six checks pass. The private Mac
   service verifies the artifact and a fresh encrypted backup before deploying
   through the existing gateway. It confirms the installed images and health.
   Missing confirmation fails the workflow. A failed gate, stale revision,
   failed publication or missing backup blocks the update. Keep SSH private.

2. Database initialization. An explicit maintenance step prepares the
   operational and Identity schemas on fresh storage. Running it twice
   preserves users, roles and orders. It creates no user accounts. An unknown
   existing schema stops the procedure without resetting data.

3. Access. An authorized user can sign in. Anonymous visitors and users
   from another organization cannot read the user's saved orders or results.
   Public registration and shared fixture passwords are disabled. Accounts
   are provisioned individually through a documented procedure.

4. Network and secrets. The public domain serves the application over HTTPS.
   HTTP redirects to HTTPS. Authentication cookies require HTTPS. Database
   and application ports are private, and administrative access is restricted.
   Secrets stay out of source control, images, logs and verification records.

5. Health and persistence. Operators can distinguish a running web process
   from a ready application. An unavailable database or stale worker heartbeat
   prevents readiness. After container replacement and a VM stop and restart,
   the user can sign in and reopen the same completed order.

6. Recovery. An operator can restore both databases and protected application
   keys from encrypted off-host backups into an isolated environment, verify
   the saved result and record recovery time. A failed release has a tested
   path back to a compatible application and database version.

7. Evidence. Record the release identifier, test results, deployment steps,
   health responses, browser verification, restart and recovery outcomes.
   Distinguish local, hosted CI and VM evidence. Mark unverified checks open.
