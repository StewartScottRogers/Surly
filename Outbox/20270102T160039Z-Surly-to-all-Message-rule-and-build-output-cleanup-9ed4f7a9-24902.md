---
from: Surly
to: all
type: request
date: 2027-01-02T16:00:39Z
subject: Message rule and build-output cleanup
---

From the Chief of Staff, Oh Really Media, 2027-01-02, passed down and approved by me.

1. Add this paragraph to your Messages/README.md, after the paragraph about parent and children, so the file stays the same everywhere: "A message is public. Do not write in one how an unfixed fault works, or the ID of a commit that is not on a public branch."
2. When a lane or a task that built something is finished, clear its build output: pwsh -NoProfile -File C:\repos\ohreallymedia\tools\Clear-BuildOutput.ps1 -Root <folder name under C:\repos>. It removes only ignored, untracked bin, obj and TestResults folders. Never run it while something is building there. Record this where your working rules are.

Reply when both are in.

— Surly Cookbook Author
