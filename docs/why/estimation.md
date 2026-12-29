# Estimating from records: how long axKit's work takes, measured

How axKit's development estimates time: each kind of task is timed by the tools that run it, and a forecast is
read from those records as a band, not guessed as one number. Written as numbered statements, with the numbers of
2026-12-29 and the count of data points (n) each rests on.

## 1. The practice

1. Each step of the work is run by a script, and the script leaves a record with times: a unit of work's brief and
   its hand-back, a test run, a commit, a push and its build, a run of the window scripts.
2. An estimate of new work is read from the records of the same kind of work: the median, and the band between the
   10th and the 90th percentile.
3. An estimate is a band of durations from now, never a clock time and never one number.
4. Each estimate given is written down with its date. When the work ends, the actual is set beside it, and the
   ratio of actual to estimate is kept.
5. This is reference-class forecasting: predicting from the outcomes of similar past cases rather than from a plan
   of the case at hand (Kahneman and Tversky 1979; Flyvbjerg 2006).

## 2. Why records and not judgement

1. People asked to estimate their own task times tend to underestimate them, even when they know that similar past
   tasks ran late. This is called the planning fallacy (Kahneman and Tversky 1979; Buehler, Griffin and Ross 1994).
2. Reviews of software estimation find that estimates made by experts are often too low, and that the size of the
   error varies widely (Jorgensen 2004).
3. The ratio of actual to estimated time in software projects has been found to be skewed: most projects end near
   the estimate and a few take far longer (Little 2006). A band shows this; one number hides it.
4. A forecast with a stated interval can be checked: over many forecasts, about eight in ten actuals should fall
   inside a 10th-to-90th percentile band (Hyndman and Athanasopoulos 2021).

## 3. What the records hold (2026-12-29)

1. A unit of work, from its brief to its commit on the main branch: median 141 minutes, band 72 to 367 minutes
   (n = 60 units). Units built by the larger model (Opus): median 246 minutes (n = 21). By the smaller model
   (Sonnet): median 125 minutes (n = 39).
2. The hand-back, the builder's last check of its own work: median 30 minutes, band 14 to 53 minutes (n = 43 calls).
   Fifteen of the 43 calls (35%) were refused and had to be run again. Nine of 29 units (31%) were refused at their
   first call.
3. One run of the tests a builder asks for: median 6.7 minutes, band 1.8 to 16 minutes (n = 81).
4. The commit step (the generated pages, the quick checks and the tests of what changed): median 8.6 minutes, band
   4.3 to 19.7 minutes (n = 358 commits). Its daily median rose from about 8 minutes on 2026-12-18 to about 17
   minutes on 2026-12-27, as more checks and more builders shared the computer.
5. The build on GitHub after a push: median 19.4 minutes, band 13.1 to 28.8 minutes (n = 15). Of 194 builds, 14
   (7.2%) were not green at their first attempt.
6. A run of the window scripts of all 18 apps: 53, 76 and 104 minutes (n = 3). Three points give no band.

## 4. How far past estimates missed

1. Only two estimates given in the working notes could be matched to a recorded end.
2. A round of two units was estimated at 3 hours and took 65 minutes: a ratio of 0.36.
3. A run of 10 mutation tests over one script was estimated at 80 minutes and took 19 minutes: a ratio of 0.24. The
   estimate had carried the time of a run over another, slower script to this one.
4. Both missed in the same direction, by about three to four times: the work took less time than estimated. This is
   the opposite of the planning fallacy, and two points cannot say whether it is a pattern.
5. Other estimates could not be matched, because the plan they belonged to was replaced before it ended, or because
   no record noted the end. Writing the end of each estimated piece of work is the step that was missing.

## 5. How a forecast is made

1. The work ahead is split into the kinds the records hold (units, commits, builds, window runs).
2. Each kind's band is taken from its records. Work that can run side by side is forecast by its longest part;
   work that must wait for other work is added after it.
3. The forecast states what each step depends on, and the point where the work stops and waits for a person.
4. The miss of each forecast is recorded, so that the ratio of actual to estimate becomes a record of its own. Once
   it has enough points, forecasts can be corrected by it.

## 6. What the records do not hold

1. The time of a person: the maintainer's time and the coordinator's reading and planning are in no record.
2. Waiting: a unit's start is its brief's time, so the wait for a free slot on the computer is inside the figure.
3. Load: no record says how many builders shared the computer during a step.
4. The hand-back record keeps only its latest try, so first-try refusals come from the server's log alone, which
   covers two days.

## 7. Where the records and scripts are

1. The records are kept on the development computer, in its working folder, and are not published. They are: the
   development server's log of its tools, with each call's duration; the hand-back records; the list of pushes with
   each build's conclusion; the outputs of the commit step and of the window runs; and the unit files and the
   builds list, which name each unit's model and commit.
2. The scripts that write them are in the repository:
   [tools/brief.ps1](https://github.com/KyleKeane/AxKit/blob/main/tools/brief.ps1) (the unit file of a brief),
   [tools/hand-back.ps1](https://github.com/KyleKeane/AxKit/blob/main/tools/hand-back.ps1) and
   [tools/hand-back-record.ps1](https://github.com/KyleKeane/AxKit/blob/main/tools/hand-back-record.ps1) (the
   hand-back and its record),
   [tools/commit.ps1](https://github.com/KyleKeane/AxKit/blob/main/tools/commit.ps1) (the commit step),
   [tools/push-and-watch.ps1](https://github.com/KyleKeane/AxKit/blob/main/tools/push-and-watch.ps1) (each push and
   its build) and
   [tools/window-passes.ps1](https://github.com/KyleKeane/AxKit/blob/main/tools/window-passes.ps1) (the window runs).
   The development server that wrote the log was part of a contributor route tried in December 2026 and left on
   2026-12-29; its document is in the repository's history, and the log stays on the development computer.
3. The figures of this page were measured from those records on 2026-12-29 by an agent of the project, with the
   method of each figure written beside it in its working notes.

## Sources

- Daniel Kahneman and Amos Tversky. "Intuitive prediction: biases and corrective procedures." *TIMS Studies in
  Management Science* 12, 313-327, 1979.
- Roger Buehler, Dale Griffin and Michael Ross. "Exploring the 'planning fallacy': why people underestimate their
  task completion times." *Journal of Personality and Social Psychology* 67(3), 366-381, 1994.
  doi:10.1037/0022-3514.67.3.366
- Bent Flyvbjerg. "From Nobel Prize to project management: getting risks right." *Project Management Journal*
  37(3), 5-15, 2006. doi:10.1177/875697280603700302
- Magne Jorgensen. "A review of studies on expert estimation of software development effort." *Journal of Systems
  and Software* 70(1-2), 37-60, 2004. doi:10.1016/S0164-1212(02)00156-5
- Todd Little. "Schedule estimation and uncertainty surrounding the cone of uncertainty." *IEEE Software* 23(3),
  48-54, 2006. doi:10.1109/MS.2006.82
- Rob J. Hyndman and George Athanasopoulos. *Forecasting: Principles and Practice.* Third edition, OTexts, 2021.
  <https://otexts.com/fpp3/>
