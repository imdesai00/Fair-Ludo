// Player statistics (humans and the three permanent bots are recorded identically) and the combined leaderboard.
const num = (v) => (Number.isFinite(v) && v >= 0 ? Math.floor(v) : 0);

export const emptyStats = () => ({ played: 0, wins: 0, ranks: [0, 0, 0, 0], captures: 0, timesCaptured: 0, tokensHome: 0, recent: [] });

export function normalizeStats(s) {
  const e = emptyStats();
  if (!s || typeof s !== 'object') return e;
  e.played = num(s.played); e.wins = num(s.wins); e.captures = num(s.captures); e.timesCaptured = num(s.timesCaptured); e.tokensHome = num(s.tokensHome);
  e.ranks = [0, 1, 2, 3].map((i) => num(s.ranks && s.ranks[i]));
  e.recent = Array.isArray(s.recent) ? s.recent.filter((r) => [1, 2, 3, 4].includes(r)).slice(-20) : [];
  return e;
}

export const winRate = (s) => (s.played ? s.wins / s.played : 0);
export const averageRank = (s) => (s.played ? (s.ranks[0] + 2 * s.ranks[1] + 3 * s.ranks[2] + 4 * s.ranks[3]) / s.played : 0);
export const captureRatio = (s) => (s.captures + s.timesCaptured ? s.captures / (s.captures + s.timesCaptured) : 0);

/**
 * Records one COMPLETED match. `players` = [{id, rank (1-4), captures, timesCaptured, tokensHome}].
 * `captures` = [{by: id, victim: id, n}] for who-captured-whom. Mutates data.stats / data.matchups.
 */
export function recordMatch(data, players, captures) {
  for (const p of players) {
    const s = (data.stats[p.id] ||= emptyStats());
    s.played++; if (p.rank === 1) s.wins++;
    s.ranks[p.rank - 1]++;
    s.captures += p.captures; s.timesCaptured += p.timesCaptured; s.tokensHome += p.tokensHome;
    s.recent.push(p.rank); if (s.recent.length > 20) s.recent.shift();
  }
  for (const c of captures) { const k = `${c.by}>${c.victim}`; data.matchups[k] = (data.matchups[k] || 0) + c.n; }
}

/** Resets numbers only: identity (id, name, avatar) lives elsewhere and is untouched. */
export function resetStats(data) {
  for (const id of Object.keys(data.stats)) data.stats[id] = emptyStats();
  data.matchups = {}; data.history = [];
}

/** Humans and bots in ONE ranking: wins, then win rate, then average rank (lower is better), then name. */
export function leaderboard(players, stats) {
  return players
    .map((p) => ({ player: p, s: stats[p.id] || emptyStats() }))
    .sort((a, b) => b.s.wins - a.s.wins || winRate(b.s) - winRate(a.s) || (a.s.played && b.s.played ? averageRank(a.s) - averageRank(b.s) : b.s.played - a.s.played) || a.player.name.localeCompare(b.player.name));
}

/** How many tokens `id` captured of each opponent, and how many each opponent captured of `id`. */
export function matchupsFor(id, matchups, players) {
  return players.filter((p) => p.id !== id).map((p) => ({ player: p, by: matchups[`${id}>${p.id}`] || 0, against: matchups[`${p.id}>${id}`] || 0 })).filter((m) => m.by || m.against);
}

// ---------------------------------------------------------------- leaderboard table (round 5)
const per = (a, b) => (b ? a / b : 0);
export const kdRatio = (s) => s.captures / Math.max(1, s.timesCaptured);
/** One row per player with every column of the leaderboard. "lose" = finished last (#4); wins = number of times #1. */
export function statRow(player, s) {
  return {
    player, played: s.played, wins: s.wins, winPer: per(s.wins, s.played), kills: s.captures, deaths: s.timesCaptured,
    killPer: per(s.captures, s.played), deathPer: per(s.timesCaptured, s.played), kd: kdRatio(s),
    second: s.ranks[1], third: s.ranks[2], lose: s.ranks[3], losePer: per(s.ranks[3], s.played),
  };
}
export const COLUMNS = [
  ['played', 'Matches'], ['wins', 'Wins'], ['winPer', 'Win / match'], ['kills', 'Kills'], ['deaths', 'Deaths'], ['killPer', 'Kills / match'],
  ['deathPer', 'Deaths / match'], ['kd', 'Kill / death'], ['second', '#2'], ['third', '#3'], ['lose', 'Lose'], ['losePer', 'Lose / match'],
];
/** Default order: win per match played (highest first), then wins, then matches played, then name. */
export function sortedRows(players, stats, key = 'winPer', dir = -1) {
  const rows = players.map((p) => statRow(p, stats[p.id] || emptyStats()));
  return rows.sort((a, b) => dir * (a[key] - b[key]) || b.wins - a.wins || b.played - a.played || a.player.name.localeCompare(b.player.name));
}
