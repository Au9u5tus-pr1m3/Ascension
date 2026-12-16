# REVIEW

Praj's verdict on each phase. **Astra may not start a phase until the one before it is marked APPROVED here.**

How it works:
1. When a phase passes all its tests, Astra adds a request below using the template, and stops.
2. Praj pulls, plays the steps in the phase file, and writes his verdict under it: `APPROVED`, or a list of fixes.
3. If there are fixes, Astra does only those, updates the request, and stops again.

Template:

```
## Phase NN: name
**Requested:** YYYY-MM-DD by Astra
**How to test:** (the steps, and anything that differs from the phase file)
**Proposals in this phase for Praj to confirm:** (items marked Proposal in the mechanics docs, and your own choices he should see)
**Known gaps:**

**Verdict:** (Praj writes here: APPROVED, or fixes)
**Date:**
```

---

No phases submitted yet.
