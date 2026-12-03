# AI Usage

**Tool:** ChatGPT

### 1. What I Asked AI to Do
- Help configure Git/GitHub integration for my locally created .NET project.
- Provide guidance on Git synchronization and branching.
- Help troubleshoot the .NET SDK and MSBuild error in VS Code.

### 2. What AI Got Wrong / What I Changed
The local and GitHub repositories had unrelated Git histories. I resolved this using:

```bash
git fetch origin
git merge origin/main --allow-unrelated-histories
```

### 3. How I Verified the Output
- Verified the GitHub remote and synchronized files.
- Checked `.gitignore` using `git check-ignore`.
- Checked the .NET SDK version and MSBuild environment variables.
- Successfully ran `dotnet build` and `dotnet test` (initial template tests).

