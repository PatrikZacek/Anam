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
