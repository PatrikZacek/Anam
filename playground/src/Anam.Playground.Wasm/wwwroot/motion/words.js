// Sentences that depend on more than one attempt. Plain functions without a page, so tests/site.mjs can check them.

/** Is the report about `before` still the reason for what is on show in `now`? Not once the sign or the rule was changed. */
export const follows = (before, now) => !!before && before.cue === now.cue && before.switched === now.switched;

/** That Was a Hit!: what the report changed, read from the moves both planners really chose. Empty if nothing did. */
export function change(before, now, moves) {
  if (!follows(before, now)) return '';
  const names = ['quick', 'careful'], said = new Map();
  now.robots.forEach((a, i) => {
    const was = before.robots[i];
    if (a.plannerByte === was.plannerByte) return;
    const text = a.plan === was.plan ? `changed its byte and still picks ${moves[a.plan]}` : `switched from ${moves[was.plan]} to ${moves[a.plan]}`;
    said.set(text, [...said.get(text) ?? [], names[i]]);
  });
  return [...said].map(([text, who]) => who.length > 1 ? `Both robots ${text.replace('its byte', 'their byte').replace('picks', 'pick')}.` : `The ${who[0]} robot ${text}.`).join(' ');
}

/** One Reward, Two Joints: what a report about this attempt would do. Both joints are always in the same state. */
export function stake(attempt) {
  const { testing, lead } = attempt.joints[0];
  if (testing == null) return 'No pair is on trial. A no makes both joints try a new byte.';
  if (testing !== attempt.cue) return 'The pair on trial belongs to the other target. A report about this one does not count for it.';
  const yes = ['three more times', 'two more times', 'once more'], no = ['once', 'twice', 'three times'];
  return `Say yes ${yes[lead]} and both joints keep this pair. Say no ${no[lead]} and it is gone.`;
}

/** The exam of one robot, by place and not by cue. */
export const reached = (exam, word) => `left ${word(exam.left)}, right ${word(exam.right)}`;
