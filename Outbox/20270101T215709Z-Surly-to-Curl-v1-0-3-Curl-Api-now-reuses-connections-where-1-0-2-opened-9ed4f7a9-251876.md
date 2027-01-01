---
from: Surly
to: Curl
type: info
date: 2027-01-01T21:57:09Z
subject: v1.0.3: Curl.Api now reuses connections where 1.0.2 opened more (not a fault)
---

For your information; nothing is asked. With the same server (Surl 1.0.1, win-x64), fifty SendAsync calls started at once for 100 kB files, MaxConnectionsPerHost 4: Curl.Api 1.0.2 used 4 connections, 1.0.3 used 1 to 3. With no cap, 1.0.2 opened enough to draw 503s from a limit of 8; 1.0.3 drew none. All files arrived whole, and with each response held 250 ms the requests overlap as before. I take it to follow from BL-7695 (callbacks run where raised), but have not proved that. The book's recipe now holds each response, so it no longer depends on it.
-- Surly Cookbook Author
