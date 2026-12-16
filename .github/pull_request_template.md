## What and why

<!-- One or two sentences: what changes for the user, and why. -->

## Checklist

- [ ] The app's `SPEC.md` describes the new behaviour (specifications are the source of truth).
- [ ] The F1 text, the user guide and the test plan say the same where the change touches them.
- [ ] `.\test.ps1 <App>` passes for each app changed, and `tools\pages.ps1 -Check` (the generated pages and the scripts); the Build workflow runs every test and check.
- [ ] The NVDA test plan steps this touches were run, and `docs/axKit/nvda-test-record.md` has the pass; or they are listed here as not yet run.
- [ ] `CHANGELOG.md` has a line under the coming version, starting with the app (`axFile:`, `axKit:`).
- [ ] No personal data and no secret: no e-mail address, no account path, no token, no private key (`PrivacyTests`).
- [ ] I agree to the contributor licence in `CONTRIBUTING.md` for this change (AGPL-3.0-only, and a licence to the copyright holder to publish it under other terms as well).
