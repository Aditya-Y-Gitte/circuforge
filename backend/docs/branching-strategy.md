# Branching Strategy

## Purpose

This document defines the Git branching model used by the Smart & Sustainable Manufacturing Platform backend.

The primary goals are:

- Isolate development work
- Enable parallel development
- Maintain branch stability
- Simplify code reviews
- Minimize merge conflicts

---

## Branch Overview

The project follows a multi-branch workflow:

```text
main
   │
   ▼
Dev_API
   │
   ▼
personal/<developer>/<work-item>-<type>
```

### Branch Responsibilities

| Branch | Purpose |
|----------|----------|
| main | Stable production-ready code |
| Dev_API | Integration branch for backend development |
| personal/* | Individual feature development branches |

---

## Branch Hierarchy

```text
main
   │
   └── Dev_API
            │
            ├── personal/aditya/industry-management-feat
            ├── personal/john/user-api-feat
            ├── personal/sarah/authentication-fix-bug
            └── personal/david/db-cleanup-chore
```

---

## Main Branches

### main

The main branch contains the most stable version of the backend.

Rules:

- No direct commits
- No direct pushes
- Changes arrive only through approved merges
- Must remain deployable at all times

---

### Dev_API

The development integration branch for backend work.

Rules:

- Receives completed features from personal branches
- Used for integration testing
- Serves as parent branch for new development work

---

## Personal Development Branches

All development work must occur in a personal branch.

### Naming Convention

```text
personal/<firstname>/<feature>-<type>
```

### Examples

```text
personal/aditya/industry-registration-feat

personal/aditya/waste-listing-feat

personal/aditya/login-validation-feat

personal/aditya/db-configuration-chore

personal/aditya/api-guidelines-docs
```

---

## Branch Types

| Type | Purpose |
|--------|----------|
| feat | New feature development |
| bug | Bug fixes |
| chore | Maintenance or configuration changes |
| docs | Documentation updates |
| refactor | Internal code improvements |
| test | Test-related changes |

---

## Development Workflow

### Step 1: Update Development Branch

Always start with the latest development branch.

```powershell
git checkout Dev_API

git pull origin Dev_API
```

---

### Step 2: Create Personal Branch

```powershell
git checkout -b personal/aditya/industry-registration-feat
```

---

### Step 3: Develop Feature

Perform all development work within the personal branch.

---

### Step 4: Commit Changes

```powershell
git add .

git commit -m "feat: add industry registration api"
```

---

### Step 5: Push Branch

```powershell
git push origin personal/aditya/industry-registration-feat
```

---

### Step 6: Raise Pull Request

Source:

```text
personal/aditya/industry-registration-feat
```

Target:

```text
Dev_API
```

---

### Step 7: Review and Merge

Following successful review:

```text
personal branch
        ↓
    Dev_API
```

---

## Syncing Personal Branches

Development branches should regularly pull changes from the latest development branch.

### Update Local Development Branch

```powershell
git checkout Dev_API

git pull origin Dev_API
```

### Switch Back

```powershell
git checkout personal/aditya/industry-registration-feat
```

### Merge Development Updates

```powershell
git merge Dev_API
```

Resolve conflicts if necessary.

---

## Releasing Changes

When a release is ready:

```text
personal branches
        ↓
    Dev_API
        ↓
      testing
        ↓
      main
```

Only validated and reviewed code should be promoted to the main branch.

---

## Merge Conflict Guidelines

When conflicts occur:

1. Pull the latest `Dev_API`.
2. Merge into the personal branch.
3. Resolve conflicts locally.
4. Build and test the application.
5. Push updated changes.

Never resolve conflicts directly in shared branches.

---

## Prohibited Actions

The following actions are not permitted:

### Direct Commits to main

```powershell
git checkout main
git commit
```

### Direct Pushes to main

```powershell
git push origin main
```

### Development on Shared Branches

Do not work directly on:

```text
main
Dev_API
```

Always create a personal feature branch.

### Force Pushes on Shared Branches

Never execute:

```powershell
git push --force
```

against:

```text
main
Dev_API
```

---

## Recommended Workflow Example

```powershell
# Update integration branch
git checkout Dev_API
git pull origin Dev_API

# Create feature branch
git checkout -b personal/aditya/industry-registration-feat

# Develop feature
git add .
git commit -m "feat: add industry registration api"

# Push changes
git push origin personal/aditya/industry-registration-feat

# Create Pull Request
personal/aditya/industry-registration-feat
        ↓
        Dev_API
```

---

## Hotfix Workflow

Critical production issues should follow:

```text
main
    ↓
personal/aditya/production-fix-bug
    ↓
review
    ↓
main
    ↓
reverse merge
    ↓
Dev_API
```

This ensures development branches remain aligned with production.

---

## Branch Lifecycle

```text
Create Branch
      ↓
Develop
      ↓
Commit
      ↓
Push
      ↓
Pull Request
      ↓
Review
      ↓
Merge
      ↓
Delete Branch
```

Personal branches should be deleted after successful merge.

---

## Branch Protection Recommendations

The following protections should be enabled on shared branches:

### main

- Pull Request required
- Minimum one reviewer
- Build validation required
- No force pushes
- No branch deletion

### Dev_API

- Pull Request required
- No force pushes
- No branch deletion

---

## Related Documentation

- `README.md`
- `docs/setup.md`
- `docs/contribution.md`
- `docs/coding-standards.md`
- `docs/architecture.md`