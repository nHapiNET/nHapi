# Contributing to nHapi

nHapi is a .NET port of the Java [HAPI](https://github.com/hapifhir/hapi-hl7v2) library for parsing and encoding HL7 v2 messages, versions 2.1 to 2.8.1, in pipe-delimited (ER7) and XML formats. This guide explains how we work so your issue or pull request (PR) lands smoothly.

## Issues first

Please search the [existing issues](https://github.com/nHapiNET/nHapi/issues) before opening a new one. When you do open one, use the [bug report or feature request template](https://github.com/nHapiNET/nHapi/issues/new/choose). For bugs, a minimal sample HL7 message and the code that fails are the most useful things you can give us. For questions about using nHapi, [Discussions](https://github.com/nHapiNET/nHapi/discussions) and the [wiki](https://github.com/nHapiNET/nHapi/wiki) are often a better fit.

Small fixes such as typos or an obvious one-line bug can go straight to a PR. For anything bigger, including new features, behaviour changes or new public API, open an issue first and agree the approach with the maintainer, @milkshakeuk. It saves you writing code we can't merge.

Please don't report security vulnerabilities in public issues. See [Security](#security) below.

## Building

You need the .NET SDK version pinned in [`global.json`](global.json). The `rollForward` setting accepts later feature bands of the same major version. The whole solution builds on Windows, Linux and macOS, but the `net462` tests only run on Windows, so use `-f net10.0` elsewhere.

`global.json` also opts `dotnet test` into Microsoft.Testing.Platform (MTP), so you pass the test project with `--project`.

```bash
# Restore packages
dotnet restore nHapi.sln --configfile build/.nuget/NuGet.config

# Build
dotnet build nHapi.sln -c Release --no-restore

# Run all tests on every target framework
dotnet test --project tests/NHapi.Base.NUnit/NHapi.Base.NUnit.csproj -c Release
dotnet test --project tests/NHapi.NUnit/NHapi.NUnit.csproj -c Release

# Run on one framework only (use this on Linux and macOS)
dotnet test --project tests/NHapi.Base.NUnit/NHapi.Base.NUnit.csproj -c Release -f net10.0

# Run a single fixture or a single test
dotnet test --project tests/NHapi.Base.NUnit/NHapi.Base.NUnit.csproj -c Release -f net10.0 --filter "FullyQualifiedName~PipeParserChoiceElementTests"
dotnet test --project tests/NHapi.Base.NUnit/NHapi.Base.NUnit.csproj -c Release -f net10.0 --filter "FullyQualifiedName~<TestMethodName>"
```

After a full build you can add `--no-build` to skip rebuilding between test runs.

## Repo layout

`src/NHapi.Base` is the core engine. It holds `PipeParser`, `DefaultXMLParser`, the `Terser`, the validation framework and the shared interfaces such as `IMessage`, `ISegment`, `IGroup` and `IType`. Most fixes and features land here.

The version models live in `src/NHapi.Model.V21` to `src/NHapi.Model.V281`, one project per HL7 version, each with `Datatype`, `Segment`, `Message`, `Group` and `EventMapping` folders. `src/NHapi.Model.V22_ZSegments` shows how to use custom Z-segments.

The tests live under `tests`. `NHapi.Base.NUnit` covers the core library and `NHapi.NUnit` covers the models end to end. `NHapi.NUnit.SourceGeneration` covers the code generator and `NHapi.Benchmarks` holds the BenchmarkDotNet benchmarks. A maintainer can add the `benchmark` label to a pull request to compare each one before and after the change on the same CI machine. The table appears in the summary of the Compare Benchmarks run.

Shared build settings live in `src/Directory.Build.props`, `src/Directory.Build.targets` and `src/SharedAssemblyInfo.cs`.

## Generated models

Never edit the `NHapi.Model.V*` projects by hand. They're generated in full by `ModelGenerator`, backed by `NHapi.SourceGeneration`, and a hand edit is lost the next time anyone regenerates. If a model is wrong, fix the generator and regenerate, or open an issue describing the problem.

The generator reads the HL7 normative database, which HL7 International licenses and we can't redistribute. If you don't have a copy, raise the model problem as an issue and we'll take it from there.

## Code style

StyleCop.Analyzers runs as part of every `dotnet build`, so there's no separate lint step. The rules come from [`.editorconfig`](.editorconfig) and [`stylecop.json`](stylecop.json).

- Indent C# with 4 spaces. Line endings follow [`.editorconfig`](.editorconfig) and [`.gitattributes`](.gitattributes), so let your editor and Git apply them.
- Prefix private fields with an underscore, such as `_fieldName`.
- Write every access modifier explicitly.
- Add XML doc comments (`/// <summary>`) to all public members.
- Start new files with the SPDX licence header below.

New files use this header. Mozilla's MPL 2.0 FAQ accepts SPDX identifiers in place of the longer Exhibit A notice:

```csharp
/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/
```

Files ported from Java HAPI keep the copyright, original file and contributor lines from HAPI's notice. Never remove those notices. When a ported file's header is updated, the SPDX lines go first and the attribution follows:

```csharp
/*
  SPDX-FileCopyrightText: 2001 University Health Network
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0

  Ported from PipeParser.java in HAPI (https://github.com/hapifhir/hapi-hl7v2).
  Originally MPL 1.1 or GPL, used under MPL 2.0 as MPL 1.1 section 6.2 allows.
  Contributor(s): Kenneth Beaton.
*/
```

## Tests

Every change to behaviour needs tests. For a bug fix, write a test that fails on `main` first, then make it pass. That proves the test catches the bug and stops it coming back.

We use NUnit with constraint-style assertions, such as `Assert.That(actual, Is.EqualTo(expected))`, rather than classic ones like `Assert.AreEqual`. Wrap related assertions in `Assert.Multiple` so they all report. Name test classes `[Subject]Tests` and test methods `[Scenario]_[Expected]` or `Test[Scenario]`.

## Behaviour changes

nHapi aims for parity with Java HAPI, and when you're unsure how something should behave, the HAPI source is a good reference. Parity isn't absolute, though. We'll change behaviour to make nHapi correct against the HL7 standard, and we weigh each change against semantic versioning.

When behaviour has to change, prefer a compatibility shim to a breaking change. For example, `LegacyXmlParser` kept the old behaviour when `XmlParser` changed in 3.2.0. Expose new parsing behaviour through `ParserOptions` rather than new constructor overloads or static settings.

When an issue or PR makes a claim about the HL7 standard, cite the HL7 version, the section number and, where it applies, the table number, so reviewers can check it. The HL7 standard is copyrighted, so describe or summarise it in your own words rather than pasting its text.

## Commits

We use [Conventional Commits](https://www.conventionalcommits.org/) to drive release notes and semantic versioning. The header takes the form `type(optional scope): description`. Write the description in the imperative present tense, start it with a lower-case letter and leave off the trailing period. No line in the message may exceed 100 characters.

| Type | Use it for | Version bump |
| --- | --- | --- |
| `feat` | a new feature | minor |
| `fix` | a bug fix | patch |
| `perf` | a performance improvement | patch |
| `docs` | documentation only | none |
| `chore` | build, tooling and dependency updates | none |
| `refactor` | a change that neither fixes a bug nor adds a feature | none |
| `test` | adding or changing tests | none |
| `ci` | CI configuration | none |
| `revert` | reverting an earlier commit | depends |

For a breaking change, add `!` after the type or scope, or add a `BREAKING CHANGE:` footer. Either one triggers a major version bump.

```text
feat: add AllowUnknownVersions option to ParserOptions
fix: correct OBX-5 type resolution when OBX-2 is missing
refactor!: rename LegacyXmlParser to XmlParserV2
```

For a revert, use `revert:` as the type, set the description to the header of the commit you're reverting, and say `This reverts commit <hash>.` in the body.

```text
revert: feat: add AllowUnknownVersions option to ParserOptions

This reverts commit a1b2c3d.
```

Please sign your commits, because `main` only accepts commits that GitHub shows as **Verified**. GitHub's guide to [signing commits](https://docs.github.com/en/authentication/managing-commit-signature-verification/signing-commits) covers SSH and GPG keys. Once signing is set up, this signs the commits already on your branch. It assumes that `upstream` is this repository and `origin` is your fork.

```bash
git fetch upstream
git rebase --force-rebase --gpg-sign upstream/main
git push --force-with-lease origin HEAD
```

If you can't sign your commits, say so in the PR. A maintainer can sign them when rebasing your branch, and you stay the author.

## Pull requests

Keep each PR focused on one issue or change, and link the issue it addresses, for example with `Fixes #123` in the description. Unrelated tidying makes a PR harder to review, so send it separately.

The `main` branch keeps a linear history, so a PR can't contain merge commits. To pick up new work from `main`, rebase your branch onto it rather than merging `main` in. Do this locally, not with GitHub's "Update branch" button, which adds a merge commit by default and can't sign commits with your key. Your branch must also be up to date with `main` before it can merge.

GitHub's "Rebase and merge" button recreates commits without their signatures, so maintainers don't use it. Once a PR is approved and its checks pass, a maintainer pushes the same signed commits to `main` as a fast-forward, and GitHub then marks the PR as merged.

Before a PR can merge, it needs these checks to pass.

- Build And Test ubuntu-latest
- Build And Test windows-latest
- Build And Test ubuntu-24.04-arm
- Codacy Security Scan
- Codacy Static Code Analysis

CodeQL also blocks a merge if it finds errors or security alerts of high severity or above. You'll need one approving review, and every review conversation must be resolved. Pushing new commits dismisses earlier approvals, so expect a fresh review after changes.

## Releases and docs

The maintainer updates the [CHANGELOG](CHANGELOG.md) and the [wiki](https://github.com/nHapiNET/nHapi/wiki) when a release goes out, so you don't need to edit either in your PR. Do describe any user-facing change clearly in the PR, as it feeds the release notes.

`README.md` ships inside the NuGet packages and appears on nuget.org, so keep it accurate for the released version. Mark anything that only applies to unreleased code as such.

## Security

Please report vulnerabilities privately using GitHub's [private vulnerability reporting](https://github.com/nHapiNET/nHapi/security/advisories/new), not in a public issue, discussion or PR. Include the nHapi version, the target framework and a way to reproduce the problem, and we'll work with you on a fix before anything is disclosed.

## Licence

nHapi is licensed under the [Mozilla Public License 2.0](LICENSE).
