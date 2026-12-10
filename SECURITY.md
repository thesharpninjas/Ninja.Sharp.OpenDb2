# Security Policy

## Supported versions

Security fixes are released for the latest minor version only. Please upgrade before reporting an issue.

| Version | Supported |
|---|---|
| 1.4.x | :white_check_mark: |
| < 1.4 | :x: |

## Reporting a vulnerability

**Please do not report security vulnerabilities through public issues, discussions or pull requests.**

Report them privately through GitHub instead:
open the [Security tab](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/security) of the repository and choose **Report a vulnerability**.

Please include:

- the affected package version and target framework;
- the operating system and Db2 driver version;
- a description of the issue and its impact;
- steps to reproduce, or a proof of concept, if possible.

## What to expect

1. The maintainers acknowledge the report and assess its impact.
2. If the vulnerability is confirmed, a fix is prepared in a private fork and a patched version is published to NuGet.
3. A GitHub security advisory is published once the fix is available, crediting the reporter unless they prefer otherwise.

Please keep the details confidential until the advisory is published.

## Scope

This policy covers the code in this repository. Vulnerabilities in third-party components should be reported to their owners:

- `Net.IBM.Data.Db2-lnx` and the IBM CLI / OLE DB drivers: [IBM PSIRT](https://www.ibm.com/trust/security-psirt);
- `System.Data.OleDb` and other .NET packages: [Microsoft Security Response Center](https://msrc.microsoft.com/).

If such a vulnerability requires a change in this library (for example a dependency update), please let us know as well.

## Security practices

- Every change is analyzed by [CodeQL](https://github.com/thesharpninjas/Ninja.Sharp.OpenDb2/actions/workflows/github-code-scanning/codeql) (GitHub default setup), and the repository is assessed weekly by [OpenSSF Scorecard](https://scorecard.dev/viewer/?uri=github.com/thesharpninjas/Ninja.Sharp.OpenDb2).
- Dependabot monitors NuGet dependencies and GitHub Actions; actions are pinned to commit SHAs.
- Workflows run with read-only permissions by default.

## Guidance for users

- Always pass values through command parameters (`AddParam`); never concatenate untrusted input into SQL text.
- Keep connection strings and credentials out of source control: use a secret store or environment variables.
- Use encrypted connections to Db2 where your environment supports them.
