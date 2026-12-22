# Compliant is not the same as usable

## What compliance checks

1. The usual standard for accessible software is the Web Content Accessibility Guidelines, WCAG.
2. WCAG is a list of rules: images have text descriptions, controls have names, everything can be reached with the
   keyboard, and others.
3. Many rules for buying and building software refer to it.
4. Tools scan a page and report which rules it breaks.
5. The rules are necessary. A page that breaks them is very likely unusable.
6. The opposite conclusion, that a page which follows the rules can be used, does not follow.

## Research findings

1. **Most of the web fails the rules.** WebAIM scans the home pages of the top million websites each year. Its
   recent reports find failures a machine can detect on about 95 of every 100.
2. **Automated tools detect part of the problems.** A study that compared several checking tools with expert
   review found that the tools caught between 14 and 38 percent of the real problems, and could test at most half
   of the rules (Vigo, Brown and Conway, 2013). The other rules need human judgement: a label can be present and
   wrong.
3. **The rules cover about half of the problems.** When blind users were observed doing real tasks on real
   websites, only about half of the problems they met were covered by a WCAG rule. Sites that followed the rules
   did not give their users noticeably fewer problems than sites that did not (Power, Freire, Petrie and Swallow,
   2012).
4. Together, these findings mean that a page can pass an automated check, and a full audit, and still prevent a
   blind person from finishing what they came to do.

## Why the gap exists

1. A checker reads the code.
2. It can tell that a button has a name.
3. It cannot tell whether the name is the right one, whether the button can be found among two hundred others,
   whether pressing it does something the user will hear about, or whether the five screens between the user and
   the goal can be crossed in a reasonable time.
4. The rules examine parts. Completing a task requires the whole path.
5. Examples of what passes a check and still prevents a person from completing a task:
   - A page with correct labels and no headings. The only way through it is from the top, one item at a time.
   - A list that updates without announcement when a button is pressed. The screen changes. Nothing is spoken.
   - Two buttons with the same name that do different things.
   - A form that can be filled in but whose error messages appear only in red.

## Testing by completing tasks

1. A student's dissertation that informs this project (see [Sources](sources.md)) tried a different way of
   testing.
2. It built a software agent that is allowed to know only what a screen reader says and to press only the keys a
   screen reader user presses.
3. It gave the agent tasks: go to this section, fill in this form, find this piece of information.
4. The agent receives what a blind user would hear. So where it gets stuck says something about the page, and not
   only about the agent.
5. The work separates two kinds of failure. In the first, the agent reasons badly: that is a fault in the agent.
   In the second, what the screen reader said was not enough for anyone to succeed, person or machine: a control
   with no name, a result that nothing announced, words that fit two different things. That is a barrier in the
   page.
6. It tested web pages made for the purpose, some built well and some built badly in ways an audit does not see.
7. Most of them passed standard automated audits.
8. The agent's success at finishing tasks on them differed widely. On the pages that were compliant but vague,
   tasks failed far more often than on the pages that were compliant and clear.
9. The audit could not tell these pages apart. Attempting the task could.
10. The agent's difficulties matched what is known about blind users: it relied more on its memory on poor pages,
    it fell back to stepping through everything when shortcuts such as jumping between headings found nothing,
    and it could not tell a failed action from one that succeeded without a word.
11. The work states its own limits. The pages were test pages, not real websites. The failures were sorted by a
    person reading the logs. The agent is presented as a tool for finding barriers, not as something that can yet
    stand in for a blind user.

## Conclusions

1. The rules are a minimum. Meeting them is where the work starts.
2. The test of accessibility is doing the task: a whole workflow, with a screen reader alone.
3. That test can be automated. axKit runs its workflows through automated checks after a change, and runs them
   again with a real screen reader listening before a release, so that what is spoken is part of what is tested.
4. A failure should be traced to its cause on the path, and the hardest step fixed first.

Next: [The measure: what a tool should show before it says accessible](measure.md).
