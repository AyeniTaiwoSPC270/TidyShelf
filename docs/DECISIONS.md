# Decisions

Choices made where `BUILD.md` was silent or could not be followed as written.

- **Where it was built.** `BUILD.md` says Claude Code runs on the owner's Windows PC. This
  build was done in a Linux cloud container, so nothing in `PC-CHECKS.md` has been run.
  `EnableWindowsTargeting` lets the Windows app compile and publish on Linux.
- **.NET SDK.** Ubuntu's `dotnet-sdk-10.0` package in the cloud container.
- **Solution file.** .NET 10 creates `Tidyshelf.slnx`.
- **Licence holder.** "Tidyshelf contributors"; change it to your name if you prefer.
- **Task 2 gate.** The gate needs a real Windows desktop, so it is *unverified*, not passed
  and not failed. Later tasks were built on top of it. Run the Task 2 checks first.
