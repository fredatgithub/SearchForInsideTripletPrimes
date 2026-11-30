# .NET Version Upgrade Plan

## Overview

**Target**: Upgrade `SearchForInsideTripletPrimes\SearchForInsideTripletPrimes.csproj` from `net9.0` to `net10.0`.
**Scope**: One small SDK-style project with no project dependencies and no NuGet packages.

### Selected Strategy
**All-at-Once** — All projects upgraded simultaneously in a single operation.
**Rationale**: One project, currently on .NET 9, with no project dependencies, no NuGet packages, and no incompatible API changes identified by the assessment.

## Upgrade Options

| Option | Selected | Why |
|--------|----------|-----|
| Upgrade Strategy | All-at-Once | The assessment identifies one SDK-style net9.0 project, no project dependencies, no NuGet packages, and no incompatible API changes, so a single atomic upgrade is appropriate. |

## Tasks

### 01-upgrade-searchforinsidetripletprimes: Upgrade the project to .NET 10

Upgrade `SearchForInsideTripletPrimes\SearchForInsideTripletPrimes.csproj` from `net9.0` to `net10.0` as one atomic change. The assessment reports an SDK-style project with no project references, no NuGet packages, and no incompatible API changes across the nine APIs analyzed. Check .NET 10 SDK availability and any `global.json` constraint, and investigate any compatibility issue that appears during restore or compilation.

Keep the target-framework change and any required compatibility fixes together; this single-project solution does not need phased or tiered work. Complete validation after the atomic changes, including the solution build and any applicable existing tests.

**Done when**: The project targets `net10.0`; dependencies restore successfully; the full solution builds with no errors; and all applicable existing tests pass.
