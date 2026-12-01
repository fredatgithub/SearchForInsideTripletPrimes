# .NET Version Upgrade

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: .NET 10 (net10.0)

## Source Control
- **Source Branch**: master
- **Working Branch**: upgrade/dotnet-version-upgrade
- **Commit Strategy**: After Each Task
- **Branch Sync**: Auto (Merge)

## Decisions
- **Upgrade Strategy**: All-at-Once

## Upgrade Options

### Strategy
- Upgrade Strategy: All-at-Once

## Strategy
**Selected**: All-at-Once
**Rationale**: The assessment identifies one SDK-style net9.0 project, no project dependencies, no NuGet packages, and no incompatible API changes, so a single atomic upgrade is appropriate.

### Execution Constraints
- Upgrade the project in one atomic operation; do not introduce project tiers or phases.
- Verify the .NET 10 SDK and `global.json` compatibility before changing the project.
- Update the target framework and address any compatibility findings together, then restore and build.
- Run the whole-solution build and applicable existing tests after the upgrade.
