# Git Setup Instructions

## Prerequisites
Install Git for Windows from: https://git-scm.com/download/win

## Setup Commands

Run these commands in PowerShell from the project directory:
`I:\Code\Projects\WindowsSearchEngine\SearchEngineChanger`

```powershell
# Navigate to project directory
cd "I:\Code\Projects\WindowsSearchEngine\SearchEngineChanger"

# Initialize git repository
git init

# Add all files (bin/ and obj/ will be excluded by .gitignore)
git add .

# Create initial commit
git commit -m "first commit"

# Set branch to main
git branch -M main

# Add remote origin
git remote add origin https://github.com/shaif-dihan/SearchEnginePolicyWindows.git

# Push to GitHub
git push -u origin main
```

## If you need to authenticate
GitHub may require authentication. You can use:
- Personal Access Token (recommended)
- GitHub CLI
- SSH keys

For Personal Access Token:
1. Go to GitHub Settings → Developer settings → Personal access tokens → Tokens (classic)
2. Generate a new token with `repo` permissions
3. Use the token as your password when prompted



