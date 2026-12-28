# Security

## What is supported

Only the newest state of `main`. There is no released version yet.

## Report a problem

Please **do not** write details of a security problem in a public issue.

1. Open the **Security** tab of this repository and choose **Report a vulnerability**.
2. If that button is not there, open an issue that says only that you found a security problem, without details. The owner
   will then open a private way to talk.

Say which commit, what an attacker could do, and how to repeat it. This is a spare-time project: there is no promised time
for an answer, and no reward.

## What counts here

The game works offline, has no accounts and sends nothing. Interesting are:

- Keys, passwords or private details that got into the repository
- An app that can be made to run foreign code or read other data on the phone
- Test functions that turn up in a release build. Development builds **can** be started in a self-driving test through `adb`,
  on purpose; do not give them to players

Problems in Unity, Android or a package belong to their makers. Tell us too, if an update would solve it.

## For contributors

Never commit signing keys, passwords or personal settings. If it happens, say so at once: the key has to be replaced, since
deleting it from the newest commit does not remove it from the history.
