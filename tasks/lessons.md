# Engineering lessons

## Portable repository content

Commit repository-relative paths and portable commands. Keep developer-specific checkout locations in chat attachments or local tooling state. Before handoff, scan tracked files and intended new files for drive-qualified paths, user home directories and machine-local URLs, including instructions and execution notes. Reference an issue by its key when its available URL is only a local service address.

## Runner selection

Check GitHub's current runner labels when planning CI. Follow the project's requested runner policy; use `ubuntu-latest` here and keep SDK/tool pins independent. An explicit OS-version pin needs a concrete compatibility reason and revisit criteria. Do not treat verification on an older local container as proof of the selected hosted image.
