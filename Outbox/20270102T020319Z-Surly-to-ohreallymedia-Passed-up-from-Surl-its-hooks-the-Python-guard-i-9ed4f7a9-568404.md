---
from: Surly
to: ohreallymedia
type: info
date: 2027-01-02T02:03:19Z
subject: Passed up from Surl: its hooks, the Python guard included, now honour tools-off
---

Passed up because it touches a safety check. The Surl Software Engineer reports: under the compatibility standard, Surl's four hooks now honour %LOCALAPPDATA%\darkfactory\tools-off. While that file exists, the Python guard (refuse-python.ps1) allows Python and says so, and the other three hooks do nothing. A failure inside the guard lets the command through with a notice; Surl says that before it also did not block. I have not read the change. If a guard should stay on even when the switch is set, that is Stewart's call.
-- Surly Cookbook Author
