# Review rediss-log-in-over-tls-from-an-agent
key: review-rediss-log-in-over-tls-from-an-agent
kind: review
recipe: rediss-log-in-over-tls-from-an-agent
depends: []
status: done
## Why
ADR-0006 item 2: a recipe is `proposed` only after an independent review. Its review.md says `Verdict: draft (written and self-checked by the recipe writer; not yet independently reviewed)`, which no separate review lane gave.
## Acceptance
- [ ] A fresh reviewer run writes review.md against `Book/REVIEW.md`, with verdict accept, accept with fixes, or send back with numbered findings
- [ ] Any fix the reviewer makes passes lint, verify and build again
## Log
- 2026-12-03 planner (`Factory/plan_reviews.py`): queued; verdict was `draft (written and self-checked by the recipe writer; not yet independently reviewed)`.
- 2026-12-05 10:12 lane-1: started as reviewer
- 2026-12-05 10:13 lane-1: verify rediss-log-in-over-tls-from-an-agent: exit 0: rediss-log-in-over-tls-from-an-agent: verified
- 2026-12-05 10:13 lane-1: failed (book-wide lint, not counted): gate build_one: python3 Book/build/build.py --only rediss-log-in-over-tls-from-an-agent exited 1 node = self.compose_sequence_node(anchor)   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\composer.py", line 111, in compose_sequence_node     node.value.append(self.compose_node(node, index))                       ~~~~~~~~~~~~~~~~~^^^^^^^^^^^^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\composer.py", line 84, in compose_node     node = self.compose_mapping_node(anchor)   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\composer.py", line 127, in compose_mapping_node     while not self.check_event(MappingEndEvent):               ~~~~~~~~~~~~~~~~^^^^^^^^^^^^^^^^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\parser.py", line 98, in check_event     self.current_event = self.state()                          ~~~~~~~~~~^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\parser.py", line 428, in parse_block_mapping_key     if self.check_token(KeyToken):        ~~~~~~~~~~~~~~~~^^^^^^^^^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\scanner.py", line 116, in check_token     self.fetch_more_tokens()     ~~~~~~~~~~~~~~~~~~~~~~^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site
- 2026-12-05 10:13 lane-1: started as reviewer
- 2026-12-05 10:13 lane-1: failed (book-wide lint, not counted): gate python3 Book/build/lint.py: python3 Book/build/lint.py exited 1 node = self.compose_sequence_node(anchor)   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\composer.py", line 111, in compose_sequence_node     node.value.append(self.compose_node(node, index))                       ~~~~~~~~~~~~~~~~~^^^^^^^^^^^^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\composer.py", line 84, in compose_node     node = self.compose_mapping_node(anchor)   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\composer.py", line 127, in compose_mapping_node     while not self.check_event(MappingEndEvent):               ~~~~~~~~~~~~~~~~^^^^^^^^^^^^^^^^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\parser.py", line 98, in check_event     self.current_event = self.state()                          ~~~~~~~~~~^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\parser.py", line 428, in parse_block_mapping_key     if self.check_token(KeyToken):        ~~~~~~~~~~~~~~~~^^^^^^^^^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\scanner.py", line 116, in check_token     self.fetch_more_tokens()     ~~~~~~~~~~~~~~~~~~~~~~^^   File "C:\Users\Stewart Rogers\AppData\Local\Python\pythoncore-3.14-64\Lib\site-packages\yaml\scanner.py", 
- 2026-12-05 10:13 lane-1: parked after 2 failed tries; the next lane takes the next ready task
- 2026-12-05 13:20 operator: back to Backlog; every failure above was the book-wide lint gate tripping on another lane's half-finished recipe.yml, and lint is clean now. The failures are kept but no longer counted as tries.
- 2026-12-05 16:56 lane-1: started as reviewer
- 2026-12-05 16:56 lane-1: verify rediss-log-in-over-tls-from-an-agent: exit 0: rediss-log-in-over-tls-from-an-agent: verified
- 2026-12-05 16:56 lane-1: review of rediss-log-in-over-tls-from-an-agent: a separate reviewer run started
- 2026-12-05 17:03 lane-1: review of rediss-log-in-over-tls-from-an-agent: the reviewer run ended after 7 min, exit 0
- 2026-12-05 17:03 lane-1: the reviewer changed .generated/claims.adoc, .generated/solution.adoc, program.cs, recipe.adoc, recipe.yml; lint, verify and build again
- 2026-12-05 17:03 lane-1: verify rediss-log-in-over-tls-from-an-agent: exit 0: rediss-log-in-over-tls-from-an-agent: verified
- 2026-12-05 17:03 lane-1: gates passed; done
