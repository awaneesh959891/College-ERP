# 4-Environment GitHub Actions CI/CD Setup Guide (`dev` → `qa` → `uat` → `prod`)

This repository ships two GitHub Actions workflows:

- **CI (`.github/workflows/ci.yml`)**: Runs on every push and pull request targeting `develop`, `release/**`, and `main`. Verifies .NET 10 Release build, automated tests, NuGet vulnerability scan, Angular ESLint + Vitest + production bundle, idempotent EF Core SQL migration script generation, and Docker container builds (`api`, `worker`, `web`).
- **CD (`.github/workflows/cd.yml`)**:
  - Push to `develop` → Builds & pushes immutable GHCR container images (`sha-<12chars>`) + SQL migration artifact → deploys to **`dev`**.
  - Push to `main` → Builds once → promotes sequentially through **`dev`** → **`qa`** → **`uat`** → **`prod`**, pausing at **`prod`** until **you** approve the deployment.
  - Manual **`workflow_dispatch`** → Deploy or promote any specific `image_tag` to `dev`, `qa`, `uat`, or `prod`.

---

## 1. Enable Mandatory Production Approval (Your Approval Required)

GitHub enforces deployment approvals through **GitHub Environments**:

1. Open your GitHub repository → **Settings** → **Environments**.
2. Create **four environments** (exact lowercase names):
   - `dev`
   - `qa`
   - `uat`
   - `prod`
3. Open the **`prod`** environment:
   - Check **Required reviewers**.
   - Add **your GitHub account** (e.g., repository owner / lead reviewer).
   - Enable **Prevent self-review** only if someone else approves your PRs; if you merge AND approve production yourself, leave *Prevent self-review* unchecked!
   - Under **Deployment branches and tags**, select **Selected branches and tags** → add `main`.
4. (Recommended) On `uat`, optionally add QA/UAT lead reviewers as well.

Whenever a workflow reaches **`Deploy to PROD (Requires Owner Approval)`**, GitHub Actions pauses automatically and sends you an email + notification with a **Review pending deployments → Approve and deploy** button.

---

## 2. Configure Per-Environment Variables & Secrets

In **Settings → Environments → (`dev` / `qa` / `uat` / `prod`)**, configure:

### Environment Variables (`vars`)
| Variable | Purpose | Example |
| --- | --- | --- |
| `DEPLOY_STRATEGY` | Target host strategy | `azure-container-apps`, `docker-ssh`, `webhook`, or `dry-run` |
| `APP_URL` | Public web URL shown in GitHub UI | `https://uat-erp.yourcollege.edu` |
| `API_HEALTH_URL` | Health check probe URL after deploy | `https://uat-api.yourcollege.edu/health` |
| `AZURE_RESOURCE_GROUP` | Only for `azure-container-apps` | `rg-collegeerp-prod` |
| `AZURE_API_APP` | Only for `azure-container-apps` | `ca-collegeerp-api-prod` |
| `AZURE_WORKER_APP` | Only for `azure-container-apps` | `ca-collegeerp-worker-prod` |
| `AZURE_WEB_APP` | Only for `azure-container-apps` | `ca-collegeerp-web-prod` |

### Environment Secrets (`secrets`)
| Secret | Required For | Notes |
| --- | --- | --- |
| `SQL_CONNECTION_STRING` | Automated EF Core migrations | Leave empty to skip CLI SQL step |
| `AZURE_CREDENTIALS` | `azure-container-apps` | `{ "clientId", "clientSecret", "tenantId" }` JSON |
| `SSH_HOST`, `SSH_USER`, `SSH_KEY` | `docker-ssh` | Host with `/opt/collegeerp/<env>/docker-compose.yml` |
| `DEPLOY_WEBHOOK_URL` | `webhook` | External CD / Portainer / Argo webhook URL |

If no deployment secrets are configured yet, `DEPLOY_STRATEGY` safely defaults to `dry-run` so you can verify GHCR container publishing, EF Core migration script generation, and your **`prod` approval gate** end-to-end immediately!
