// Layout for tokens sharing one square. Everything stays INSIDE the square (so nothing looks like it moved forward): the more
// tokens, the smaller each one. Units: cell widths; radius 0.36 is a lone token.
export const BASE_RADIUS = 0.36;

export function stackLayout(n) {
  if (n <= 1) return { scale: 1, offsets: [[0, 0]] };
  const table = {
    2: { scale: 0.72, offsets: [[-0.2, 0], [0.2, 0]] },
    3: { scale: 0.62, offsets: [[-0.2, -0.17], [0.2, -0.17], [0, 0.2]] },
    4: { scale: 0.55, offsets: [[-0.22, -0.2], [0.22, -0.2], [-0.22, 0.2], [0.22, 0.2]] },
  };
  if (table[n]) return table[n];
  const cols = Math.ceil(Math.sqrt(n)), rows = Math.ceil(n / cols), step = 0.86 / cols;
  const offsets = [];
  for (let i = 0; i < n; i++) offsets.push([((i % cols) - (cols - 1) / 2) * step, (Math.floor(i / cols) - (rows - 1) / 2) * step]);
  return { scale: Math.min(0.55, (step * 0.48) / BASE_RADIUS), offsets };
}
