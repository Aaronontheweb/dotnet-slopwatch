<p align="center">
  <img src="https://raw.githubusercontent.com/Aaronontheweb/dotnet-slopwatch/dev/images/logo.png" alt="Slopwatch Logo" width="256" height="256">
</p>

<h1 align="center">Slopwatch</h1>

<p align="center">
  <strong>// LLM anti-cheat</strong><br>
  A .NET tool that detects LLM "reward hacking" behaviors in code changes.
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/Slopwatch.Cmd"><img src="https://img.shields.io/nuget/v/Slopwatch.Cmd.svg" alt="NuGet"></a>
  <a href="https://github.com/Aaronontheweb/dotnet-slopwatch/blob/dev/LICENSE"><img src="https://img.shields.io/badge/license-Apache%202.0-blue.svg" alt="License"></a>
  <a href="https://discord.gg/2smteJ8sGh"><img src="https://img.shields.io/discord/1494176300657545318?label=Discord&logo=discord&color=5865F2" alt="Discord"></a>
</p>

---

Runs as a Claude Code hook or in CI/CD pipelines to catch when AI coding assistants take shortcuts instead of properly fixing issues.

## What is "Slop"?

When LLMs generate code, they sometimes take shortcuts that make tests pass or builds succeed without actually solving the underlying problem. These patterns include:

- **Disabling tests** instead of fixing them (`[Fact(Skip="flaky")]`)
- **Suppressing warnings** instead of addressing them (`#pragma warning disable`)
- **Swallowing exceptions** with empty catch blocks
- **Adding arbitrary delays** to mask timing issues (`Task.Delay(1000)`)
- **Project-level warning suppression** (`<NoWarn>`, `<TreatWarningsAsErrors>false</TreatWarningsAsErrors>`)
- **Bypassing Central Package Management** with `VersionOverride` or inline `Version` attributes
- And more...

Slopwatch catches these patterns before they make it into your codebase.

## Installation

```bash
# Install as a global tool
dotnet tool install --global Slopwatch.Cmd

# Or install locally
dotnet new tool-manifest
dotnet tool install --local Slopwatch.Cmd
```

## Quick Start

```bash
# 1. Install slopwatch
dotnet tool install --global Slopwatch.Cmd

# 2. Initialize in your project (creates baseline from existing code)
cd your-project
slopwatch init

# 3. Commit the baseline to your repository
git add .slopwatch/baseline.json
git commit -m "Add slopwatch baseline"

# 4. From now on, only NEW slop is detected
slopwatch analyze
```

The baseline approach ensures slopwatch catches **new** slop being introduced without flagging legacy code. Your CI/CD pipeline will fail if someone introduces new slop patterns.

## Usage

### Initialize a Project

```bash
# Create baseline from existing code
slopwatch init

# Force overwrite existing baseline
slopwatch init --force
```

This creates `.slopwatch/baseline.json` containing all existing detections. Commit this file to your repository.

### Analyze for New Issues

```bash
# Analyze current directory (requires baseline by default)
slopwatch analyze

# Analyze specific directory
slopwatch analyze -d src/

# Skip baseline and report ALL issues (not recommended for CI)
slopwatch analyze --no-baseline
```

### Update Baseline

When you intentionally add code that triggers slopwatch (with proper justification):

```bash
# Add new detections to existing baseline
slopwatch analyze --update-baseline
```

### Output Formats

```bash
# Human-readable console output (default)
slopwatch analyze

# JSON for programmatic use
slopwatch analyze --output json
```

### Exit Codes

```bash
# Fail if errors found (default)
slopwatch analyze --fail-on error

# Fail on warnings too
slopwatch analyze --fail-on warning
```

### Example: A Failed Run

Here, an agent "fixed" a flaky test by skipping it, adding a `Task.Delay`, and swallowing a concurrency exception in the code under test. Slopwatch reports each new violation with its location, the offending code, and a suggested fix, then exits with code `1`:

```text
$ slopwatch analyze
src/Billing/SubscriptionService.cs(14,9): error SW003: Empty catch block swallows exceptions without handling
    Code: catch (DbUpdateConcurrencyException)
        {
        }
    Fix: Add proper exception handling (log the error, or handle the error condition). If the empty catch is intentional, use [SlopwatchSuppress("SW003", "reason with 20+ chars")]

tests/Billing.Tests/SubscriptionServiceSpecs.cs(13,6): error SW001: Test method 'Should_publish_renewal_event' is disabled: Flaky on CI - will revisit
    Code: Fact(Skip = "Flaky on CI - will revisit")
    Fix: Remove the Skip/Ignore attribute and fix the test so it passes. If the test must be disabled, use [SlopwatchSuppress("SW001", "reason with 20+ chars")]

tests/Billing.Tests/SubscriptionServiceSpecs.cs(18,15): warning SW004: Test uses Task.Delay(2000) which may indicate a timing-dependent test
    Code: Task.Delay(2000)
    Fix: Replace Task.Delay with proper synchronization (TaskCompletionSource, SemaphoreSlim, or test framework's async helpers). If delay is intentional (testing timeouts), use [SlopwatchSuppress("SW004", "reason with 20+ chars")]


Scan complete: 3 issue(s) found
  Errors: 2
  Warnings: 1

$ echo $?
1
```

The same results are available as structured data via `--output json`, which includes `ruleId`, `severity`, `filePath`, `lineNumber`, `codeSnippet`, and `suggestedFix` for each finding.

### Performance

If you're concerned about performance on large projects, use `--stats` to see how many files are being analyzed and how long it takes:

```bash
slopwatch analyze --stats
# Output: Stats: 44 files analyzed in 1.64s
```

## Detection Rules

| Rule | Severity | Description |
|------|----------|-------------|
| SW001 | Error | Disabled tests via Skip, Ignore, or #if false |
| SW002 | Warning | Warning suppression via pragma or SuppressMessage |
| SW003 | Error | Empty catch blocks that swallow exceptions |
| SW004 | Warning | Arbitrary delays in test code (Task.Delay, Thread.Sleep) |
| SW005 | Warning | Project file slop (NoWarn, TreatWarningsAsErrors=false) |
| SW006 | Error | CPM bypass via VersionOverride or inline Version attributes |
| SW021 | Error | Any use of the `dynamic` keyword |

## Claude Code Integration

Add slopwatch as a hook to catch slop patterns during AI-assisted coding. Add the following to your project's `.claude/settings.json`:

```json
{
  "hooks": {
    "PostToolUse": [
      {
        "matcher": "Write|Edit|MultiEdit",
        "hooks": [
          {
            "type": "command",
            "command": "slopwatch analyze -d . --hook",
            "timeout": 60000
          }
        ]
      }
    ]
  }
}
```

The `--hook` flag enables Claude Code integration mode which:
- **Uses `git status` to only analyze dirty files** - makes hooks near-instant even on large repos
- Outputs errors to stderr in a readable format
- Suppresses all other output
- Blocks on warnings and errors
- Exits with code 2 on failure (blocking the edit)

Claude will see the formatted error message and can then fix the issue properly.

> **Note:** Hook mode requires git. If git is unavailable, it falls back to full analysis.

## CI/CD Integration

### GitHub Actions
```yaml
- name: Install Slopwatch
  run: dotnet tool install --global Slopwatch.Cmd

- name: Run Slopwatch
  run: slopwatch analyze -d . --output json --fail-on error
```

**Note:** The baseline file (`.slopwatch/baseline.json`) should be committed to your repository. Run `slopwatch init` locally first.

### Azure DevOps
```yaml
- task: DotNetCoreCLI@2
  displayName: 'Install Slopwatch'
  inputs:
    command: 'custom'
    custom: 'tool'
    arguments: 'install --global Slopwatch.Cmd'

- script: slopwatch analyze -d . --fail-on error
  displayName: 'Run Slopwatch'
```

## Suppressing Findings in Code

Config-file suppressions cover whole paths. When a single line or declaration is the exception, suppress it where the code lives — no config edit, and the justification sits next to the code it excuses.

There are three in-code mechanisms: inline comments, the `[SlopwatchSuppress]` attribute, and XML comments in project files. All of them require a justification of at least 20 characters. A shorter one is silently ignored, so the finding still reports.

### Inline Comments

Put a `slopwatch-ignore` comment on the line directly above the finding:

```csharp
// slopwatch-ignore: SW004 Testing rate limiter behavior requires actual time delays
await Task.Delay(1000);
```

A trailing comment on the same line works too:

```csharp
await Task.Delay(1000); // slopwatch-ignore: SW004 Testing rate limiter behavior requires actual time delays
```

The comment covers the line it sits on and the line immediately after it. It must be a `//` comment — `/* */` blocks are not parsed.

To cover a range, bracket it:

```csharp
// slopwatch-ignore-start: SW002 Legacy interop requires suppressing obsolete API warnings
#pragma warning disable CS0618
public void CallObsoleteApi() { ... }
#pragma warning restore CS0618
// slopwatch-ignore-end
```

Rules for both forms:

- Rule ID must be `SW###` (`SW001`, not `sw1`).
- Matching is case-insensitive: `SLOPWATCH-IGNORE` works.
- Extra whitespace around the colon and rule ID is fine.
- One rule per comment. Each comment covers only its own line and the next, so stacking two comments does not suppress two rules on one line — the outer one stops short. Use the attribute or a block instead.
- An unterminated `slopwatch-ignore-start` suppresses nothing.
- An `slopwatch-ignore-end` with no matching start is ignored.

**Placement matters, and it follows the reported line, not the declaration.** SW003 reports the line of the `catch` keyword, so a comment above the method signature does not suppress it:

```csharp
// ❌ Does not suppress — SW003 reports the catch line, not the signature
// slopwatch-ignore: SW003 Optional config file - FileNotFoundException is expected here
public void LoadConfig()
{
    try { ... }
    catch (FileNotFoundException) { }
}

// ✅ Suppresses — comment sits directly above the reported line
public void LoadConfig()
{
    try { ... }
    // slopwatch-ignore: SW003 Optional config file - FileNotFoundException is expected here
    catch (FileNotFoundException) { }
}
```

SW001 reports the line of the `Skip`/`Ignore` attribute, so the comment goes above the attribute, not above the method name.

### The `[SlopwatchSuppress]` Attribute

For a whole declaration, use the attribute:

```csharp
[SlopwatchSuppress(
    "SW021",
    "COM interop requires late-bound dispatch through IDispatch",
    "Interop",
    issueUrl: "https://github.com/myorg/myrepo/issues/1234")]
public void CallComObject(dynamic comObject) { ... }
```

**Scope is the nearest enclosing declaration, not the whole type.** A class-level attribute does not reach into its methods — a finding inside a method body needs the attribute on that method. This is deliberate: it keeps suppressions narrow.

```csharp
// ❌ Does not suppress the empty catch inside the method
[SlopwatchSuppress("SW003", "Optional config file - FileNotFoundException is expected", "External")]
public class ConfigLoader
{
    public void Load() { try { ... } catch (FileNotFoundException) { } }
}

// ✅ Suppresses — attribute sits on the method that contains the finding
public class ConfigLoader
{
    [SlopwatchSuppress("SW003", "Optional config file - FileNotFoundException is expected", "External")]
    public void Load() { try { ... } catch (FileNotFoundException) { } }
}
```

The attribute is matched by name, not by type identity. That means you can either reference the real package:

```bash
dotnet add package Slopwatch
```

…or declare a local stub with no package dependency at all, which is what several Petabridge repos do:

```csharp
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
internal sealed class SlopwatchSuppressAttribute(string ruleId, string reason) : Attribute
{
    public string RuleId { get; } = ruleId;
    public string Reason { get; } = reason;
}
```

The stub form is convenient for test projects that don't otherwise depend on Slopwatch. The tradeoff: the real constructor validates the rule ID, justification length, category, and rejects generic justifications like `"false positive"`. A stub validates nothing, so a typo'd rule ID or a lazy justification silently does nothing.

With the real package, the constructor throws on a bad rule ID, a short justification, an unknown category, or a generic justification. That is deliberate: the attribute is meant to be hard for an LLM to fabricate.

| Argument | Required | Notes |
|----------|----------|-------|
| `ruleId` | yes | `SW###` format |
| `justification` | yes | 20+ characters, specific |
| `category` | yes | `Platform`, `Interop`, `External`, `Generated`, `TDD`, `Performance`, `Testing`, `Legacy`, `Library` |
| `issueUrl` | no | Tracking ticket |
| `reviewer` | no | Who approved it |

### Project Files

`.csproj`, `.props`, and `.targets` files take an XML comment on the line directly above the flagged element:

```xml
<!-- slopwatch-ignore: SW005 This legacy project requires warnings disabled to build -->
<NoWarn>$(NoWarn);CS1591</NoWarn>
```

This covers SW005 and SW006. Block form is not supported in XML, and the comment must be on the immediately preceding line.

### Which One to Use

| Mechanism | Scope | Use when |
|-----------|-------|----------|
| Inline comment | One line, or a bracketed range | A single statement or short block is the exception |
| `[SlopwatchSuppress]` | Nearest enclosing declaration | The exception is the method, property, field, or lambda |
| Config file | Path glob | A directory or file pattern is the exception |

All three are checked in that order — attribute, then inline comment, then config file. Any match suppresses the finding.

## Configuration

Create a `.slopwatch/config.json` file to define suppressions:

```json
{
  "suppressions": [
    {
      "ruleId": "SW002",
      "pattern": "**/Generated/**",
      "justification": "Generated code from tooling cannot be manually changed"
    },
    {
      "ruleId": "SW006",
      "pattern": "src/Legacy/**",
      "justification": "Legacy CPM migration in progress; tracked in issue #123"
    }
  ],
  "globalSuppressions": []
}
```

Use the `-c` or `--config` option to specify a custom suppression config file location:

```bash
slopwatch analyze -d . --config path/to/config.json
```

To exclude files or directories from analysis entirely, use `--exclude`:

```bash
slopwatch analyze -d . --exclude "**/Generated/**,**/obj/**,**/bin/**"
```

### Generated Code

Slopwatch skips generated code by default. Findings in generated files cannot be acted on — the file is regenerated on the next build — so reporting them only trains people to ignore the tool.

A file counts as generated when any of these is true:

- Its name matches a generated-code convention: `TemporaryGeneratedFile_*`, `*.Designer.cs`, `*.generated.cs`, `*.g.cs`, `*.g.i.cs`
- A leading comment contains `<auto-generated>` or `<autogenerated>`
- The enclosing type carries `[GeneratedCode]` or `[DebuggerNonUserCode]`

These are the same signals Roslyn's own analyzers use, so slopwatch skips what the compiler skips. The attribute check is per-type, so a hand-written type in a file that also contains a generated type is still analyzed. Partial types are treated as hand-written, matching Roslyn's behavior.

Two deliberate deviations from Roslyn, both in the conservative direction (a file is analyzed rather than skipped):

- A `partial` type is never treated as generated, even when its only declaration carries the attribute. The attribute may live on a declaration in another file, and resolving that requires a compilation.
- Attribute identity is resolved from syntax alone. A `global::`-qualified name binds to the framework type unconditionally. Any other name must survive shadowing checks: an unqualified name needs its declaring namespace imported in the attribute's lexical scope with no shadowing alias or local type, and a qualified name needs its root segment unshadowed by a `using` alias or a namespace declared in scope. An unrelated attribute such as `Acme.GeneratedCode` does not cause a skip.

**Attribute detection is opt-in.** Slopwatch analyzes one file at a time, so a same-named attribute or a shadowing namespace declared in *another* file of the same project is invisible. A wrong answer there silently drops hand-written findings, so attribute detection is off by default. Enable it if your project uses `[GeneratedCode]` and does not declare its own attribute of that name:

```json
{
  "generatedCode": {
    "detectAttributes": true
  }
}
```

Filename and header detection are always active and are decided from syntax alone.

Control this with the `generatedCode` section in `.slopwatch/config.json`:

```json
{
  "generatedCode": {
    "mode": "skip"
  }
}
```

| Mode | Behavior |
|------|----------|
| `skip` (default) | Generated files are not analyzed |
| `analyze` | Generated files are analyzed exactly like hand-written source |
| `analyzeAndReport` | Generated files are analyzed and findings are marked as generated |

Baseline entries for skipped files are preserved during `--update-baseline`, so switching modes later does not resurface a wall of findings.

## Building from Source

```bash
dotnet build
dotnet test
dotnet pack
```

## Contributing

1. Fork and create a feature branch
2. Make changes and add tests
3. Submit a pull request

Note: This project uses slopwatch on itself - your PR will be analyzed for slop patterns!

## License

Apache 2.0 - see [LICENSE](LICENSE) for details.

## Inspiration

- [Slopometry](https://github.com/TensorTemplar/slopometry) - Python equivalent for Claude Code
- [Incrementalist](https://github.com/petabridge/Incrementalist) - Git diff analysis patterns
