# Security Policy

## Supported Versions

Security fixes are provided for the latest published release (currently
**v1.4.1**) and for the immediately previous release when practical. Users on
v1.4.0 should update manually because its automatic updater cannot detect newer
releases.

## Reporting Security Vulnerabilities

Please report suspected vulnerabilities privately through the repository's
**Security → Advisories → Report a vulnerability** workflow, or open a GitHub
Issue if private reporting is unavailable.

Do not include passwords, tokens, cookies, private URLs, or personal files in a
public issue. A short reproduction with the HyperDL version, Windows version,
and affected component is enough to start.

## Update trust

Automatic updates are checksum-verified against the release's
`SHA256SUMS.txt` and require explicit user confirmation. The installer is not
Authenticode-signed; release checksums come from the same GitHub release and
therefore do not protect against a compromised release. See
[Update security and behavior](docs/reference/UPDATE_SECURITY.md).

Traditional Chinese: [安全性政策](SECURITY.zh-TW.md).
