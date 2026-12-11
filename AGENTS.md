# Working on this package

Follow [CONTRIBUTING.md](CONTRIBUTING.md) for branch names, implementation checkpoints, testing, feature integration, and release publication.

- Branch from `origin/develop` for routine changes and squash-merge their PRs into `develop`. Merge approved release and hotfix PRs into `main` with a merge commit and tag that commit.
- Get explicit approval for each commit, push, feature merge, or release operation. An instruction that names multiple operations authorizes those operations together.
- Keep the view request API unmanaged, compatible with `ISystem` and `EntityCommandBuffer`. GameObject creation belongs to Presentation.
- Keep the core package and its tests usable without Addressables.
