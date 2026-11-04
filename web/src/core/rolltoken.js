// The ONLY way to obtain a roll the rules engine will accept.
// dice.js is the sole production importer of `mintRoll` (a source-guard test enforces this), which is the JS equivalent of
// the C# RollResult's internal constructor: nothing else in the app can fabricate a die roll.

const ISSUED = new WeakSet();

/** `restricted` marks a roll drawn from 1-5 because the player had just rolled two sixes. */
export function mintRoll(seat, value, restricted = false) {
  const roll = Object.freeze({ seat, value, restricted: !!restricted });
  ISSUED.add(roll);
  return roll;
}

export function isIssuedRoll(roll) {
  return typeof roll === 'object' && roll !== null && ISSUED.has(roll);
}
