# Security and stability

IceBar runs as the current user and loads a native XAML diagnostics client into the Windows desktop shell. A problem in that client can affect Explorer. The Beta is unsigned. Do not weaken Windows protections to run it.

## Report a security issue

Use the repository's **Security → Report a vulnerability** option for a private report when available. If that option is unavailable, open a public issue asking the maintainer to enable private reporting. Keep technical details private until a channel is available.

Include the IceBar version, Windows build and impact. Do not attach access tokens, memory dumps, complete event logs or unredacted screenshots. There is no automated crash upload. During the Beta, only the newest prerelease is a target for security fixes.

## If Explorer is unstable

Stop testing. Select **Normal**, disable startup in Settings and choose **Exit**. If necessary, disable IceBar in Windows Startup apps and sign out. See [recovery instructions](RECOVERY.md).
