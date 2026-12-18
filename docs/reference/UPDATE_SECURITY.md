# Update security and behavior

HyperDL checks the project's GitHub Releases API for the latest stable release.
The check is best effort and disabled when "Check GitHub for a newer version at
startup" is off. A manual **Check for updates now** action is available in
Settings.

## Flow

1. Read `https://api.github.com/repos/ebcsj/HyperDL/releases/latest`.
2. Ignore drafts and require an HTTPS GitHub release URL, an installer asset,
   and `SHA256SUMS.txt`.
3. Download the installer into a unique temporary directory.
4. Parse the expected SHA-256 for the exact installer file name and hash the
   download locally.
5. On a mismatch, delete the installer and stop.
6. Ask the user before installing. The default is enabled, but installation
   always requires an explicit **Yes**.
7. Recompute the SHA-256 immediately before launching the installer.
8. On **No**, delete the installer and remember the skipped release. Closing
   HyperDL never launches a declined installer.

## Trust model and residual risk

- Transport uses the platform TLS certificate validation defaults.
- The checksum file is downloaded from the same GitHub release. It detects
  corruption and accidental mismatches, not a compromised GitHub repository or
  release. It is not a substitute for a separately signed manifest.
- The installer is not Authenticode-signed, so Windows SmartScreen may warn.
- A future signed-manifest or Authenticode flow would require a protected
  signing key and a release process outside this repository.
- v1.4.0's version parser rejected the SDK's `+<commit>` metadata, so its
  updater could not detect releases. v1.4.1 fixes this; v1.4.0 users must
  install v1.4.1 manually once.

## Non-goals

- Silent installation.
- Downgrades.
- Update feeds other than the official GitHub repository.
- Running an update without checksum verification and explicit confirmation.
