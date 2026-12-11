# Development and releases

`main` is the published line. `develop` holds changes for the next release. Use pull requests for both shared branches. If `develop` has not been initialized yet, create it once from the latest `origin/main`.

## Develop a change

1. Fetch `origin` and branch from `origin/develop`. Use a short descriptive name, such as `feat/prefab-pooling`, `fix/view-cleanup`, `docs/view-lifecycle`, or `codex/view-cleanup`.
2. Define the scope and acceptance criteria. For a bug, record how to reproduce it and what should happen after the fix. For an API change, describe how it affects existing consumers.
3. Implement and verify the change in buildable steps. Run relevant Unity tests. For core runtime changes, run EditMode and PlayMode in a project without Addressables. For adapter changes, also verify a supported Addressables setup. Keep the ECB request API unmanaged and GameObject creation in Presentation.
4. Update affected docs and samples. Add user-visible changes under `## [Unreleased]` in `CHANGELOG.md`.
5. Open a PR into `develop` with the scope, acceptance criteria, and verification results. After approval and passing checks, use **Squash and merge**. Keep the shared branches and clean up merged topic branches with maintainer approval.

## Publish a release

1. Plan the release using SemVer. The `version` in `package.json` on `develop` is the next planned version once the first cycle is initialized. Confirm that it matches the changes you are shipping and that `vX.Y.Z` is available.
2. Prepare the version, dated changelog section, changelog link, and pinned install URL in `README.md`. Land preparation changes in `develop` via a PR. Open the release PR from `develop` into `main`. If development needs to continue while the release scope is frozen, cut `release/vX.Y.Z` from `develop` and open the release PR from that branch after merging preparation changes there.
3. Verify the release candidate with the full package test suite in Unity, including the core setup without Addressables and the optional adapter setup. Smoke-test the pinned package layout by installing the candidate from its commit or branch in a clean Unity project. Run affected Player tests when the release changes Player behavior. Record the results in the PR and get maintainer approval to publish.
4. Use **Create a merge commit** for the release PR. Tag the resulting commit on `main` with an annotated `vX.Y.Z` matching `package.json` and publish the GitHub Release from that tag using the matching changelog notes. Verify the tag, release, and pinned install URL.
5. If the release used `release/vX.Y.Z`, merge `main` back into `develop` through a PR with a merge commit so release-only fixes and metadata reach the development line. Prepare the next planned version on `develop` in a small `chore/version-X.Y.Z` PR. Use the next minor version by default and adjust for the intended scope. Keep the README install URL pinned to the published tag until the next release is prepared.

## Ship a hotfix

1. Cut `hotfix/vX.Y.Z` from the latest `origin/main` for an urgent defect in the published package. Use the next patch version and prepare its release metadata on the hotfix branch. Develop each fix on a `fix/<topic>` branch from the hotfix branch and squash-merge it back through a PR.
2. Open the hotfix PR into `main`. Verify and publish it the same way as a regular release, with a merge commit, annotated tag, and GitHub Release.
3. Merge `main` back into `develop` with a merge commit through a PR from `chore/back-merge-vX.Y.Z`. Keep the planned development version and pending changelog entries while bringing in the hotfix entry and the published installation URL.
