# Security

Report a vulnerability privately to the maintainers through the security advisory form of the repository, not in a public issue. Include the version and steps to reproduce.

- Vehicle operations pass an `ISafetyPolicy` and are recorded in an audit trail. The default policy records an authorization reference but does not verify it.
- The operations application has accounts, but serves plain HTTP on localhost. Put it behind HTTPS before you open it to a network.
- The gallery and the API template have no sign-in. Do not expose them to an untrusted network without one.
- Gallery plugins run with full trust.
- The diagnostic assistant can send trouble codes, live data and the complaint text to a language model service that you choose. It does not send the VIN. Do not put personal data in the complaint.
- Keep credentials in environment variables or a secret store, never in the repository.

Created by Gravicode Studios, led by Kang Fadhil. Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
